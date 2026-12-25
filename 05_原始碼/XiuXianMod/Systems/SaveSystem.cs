using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using XiuXianMod.Core;
using XiuXianMod.Data;

namespace XiuXianMod.Systems
{
    /// <summary>寫進存檔的側表外層（含版本號；entries 為各修士資料）。</summary>
    [Serializable]
    public class SideTableSaveData
    {
        /// <summary>存檔格式版本。0＝沒有版本欄位的舊資料（視同 v1 盡量讀）。</summary>
        public int version;
        public List<CultivatorData> entries;
    }

    /// <summary>
    /// 存檔讀寫集中地（定稿 §2.4-5）：
    ///   - 存檔識別鍵：MapStats.custom_data 的 xxm_world_uid（模組自寫 UUID）
    ///   - 修士側表：MapStats.custom_data 的 xxm_sidetable（JSON，含版本號）
    ///   - 缺欄位回預設、未知值清理、壞資料不讓遊戲爆 → 一律走 LoadTable() 的清理流程
    /// 所有 custom_data 存取都包 try/catch，失敗只記警告並回傳空資料。
    /// </summary>
    public static class SaveSystem
    {
        public const int SchemaVersion = 3; // v3（P4）：masterActorId／sectJoinDay／guaranteedBreakthrough

        // ------------------------------------------------------------------
        // custom_data 基本讀寫
        // ------------------------------------------------------------------

        public static string ReadCustomString(MapBox pWorld, string pKey)
        {
            try
            {
                if (pWorld == null || pWorld.map_stats == null || pWorld.map_stats.custom_data == null)
                {
                    return null;
                }
                string value;
                pWorld.map_stats.custom_data.get(pKey, out value, "");
                return value;
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[SaveSystem] 讀 custom_data[" + pKey + "] 失敗：" + e.Message);
                return null;
            }
        }

        public static bool WriteCustomString(MapBox pWorld, string pKey, string pValue)
        {
            try
            {
                if (pWorld == null || pWorld.map_stats == null || pWorld.map_stats.custom_data == null)
                {
                    return false;
                }
                pWorld.map_stats.custom_data.set(pKey, pValue ?? "");
                return true;
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[SaveSystem] 寫 custom_data[" + pKey + "] 失敗：" + e.Message);
                return false;
            }
        }

        // ------------------------------------------------------------------
        // 存檔識別鍵（世界 UUID）
        // ------------------------------------------------------------------

        /// <summary>讀目前世界的存檔識別鍵；沒有（新世界／舊檔）回 null。</summary>
        public static string ReadWorldUid(MapBox pWorld)
        {
            return ReadCustomString(pWorld, Keys.SaveWorldUid);
        }

        /// <summary>讀存檔識別鍵；沒有就產生一個新 UUID 並寫回 custom_data（新世界／舊檔相容）。</summary>
        public static string EnsureWorldUid(MapBox pWorld)
        {
            string uid = ReadWorldUid(pWorld);
            if (string.IsNullOrEmpty(uid))
            {
                uid = Guid.NewGuid().ToString("N");
                bool ok = WriteCustomString(pWorld, Keys.SaveWorldUid, uid);
                ModClass.LogInfo("[SaveSystem] 新產生世界識別鍵 uid=" + uid + "（寫入" + (ok ? "成功" : "失敗") + "）");
            }
            return uid;
        }

        // ------------------------------------------------------------------
        // 側表：存
        // ------------------------------------------------------------------

        /// <summary>把側表寫進 MapStats.custom_data（整張表序列化）。成功回 true。</summary>
        public static bool SaveTable(MapBox pWorld, IEnumerable<CultivatorData> pEntries)
        {
            try
            {
                if (pWorld == null || pWorld.map_stats == null || pWorld.map_stats.custom_data == null)
                {
                    return false;
                }
                List<CultivatorData> entries = pEntries == null ? new List<CultivatorData>() : new List<CultivatorData>(pEntries);
                // 2026-12-25 手動存檔實測：JsonUtility.ToJson(SideTableSaveData) 只輸出 {"version":1}，
                // entries 整個消失（讀檔「還原=0」，只靠 RootLifecycle 依 trait 重建靈根、境界／修為遺失）。
                // 改用手動 JSON 序列化，確保每筆修士資料都寫進存檔。
                string json = SerializeTableManually(entries);
                bool ok = WriteCustomString(pWorld, Keys.SaveSideTable, json);
                if (!ok)
                {
                    ModClass.LogWarning("[SaveSystem] SaveTable 寫入 custom_data 失敗（筆數=" + entries.Count + "）");
                }
                return ok;
            }
            catch (Exception e)
            {
                ModClass.LogError("[SaveSystem] SaveTable 例外：" + e);
                return false;
            }
        }

        /// <summary>手動序列化側表（actorId 為 long，避免 Unity JsonUtility 對欄位型別的相容性問題）。</summary>
        private static string SerializeTableManually(List<CultivatorData> pEntries)
        {
            var sb = new StringBuilder(64 + (pEntries != null ? pEntries.Count : 0) * 128);
            sb.Append("{\"version\":").Append(SchemaVersion).Append(",\"entries\":[");
            if (pEntries != null)
            {
                bool first = true;
                for (int i = 0; i < pEntries.Count; i++)
                {
                    CultivatorData e = pEntries[i];
                    if (e == null)
                    {
                        continue;
                    }
                    if (!first)
                    {
                        sb.Append(',');
                    }
                    first = false;
                    sb.Append("{\"actorId\":").Append(e.actorId);
                    sb.Append(",\"rootId\":");
                    AppendJsonString(sb, e.rootId ?? "");
                    sb.Append(",\"rootTier\":").Append(e.rootTier);
                    sb.Append(",\"elementMask\":").Append(e.elementMask);
                    sb.Append(",\"realmId\":");
                    AppendJsonString(sb, e.realmId ?? "");
                    // 存檔路徑最後一道保險：即使記憶體出現 NaN／Infinity／負數，也不寫出非標準 JSON token。
                    double cult = e.cultivation;
                    if (double.IsNaN(cult) || double.IsInfinity(cult) || cult < 0.0) cult = 0.0;
                    else if (cult > 1e15) cult = 1e15;
                    sb.Append(",\"cultivation\":").Append(cult.ToString("R", CultureInfo.InvariantCulture));
                    float bonus = e.breakthroughBonus;
                    if (float.IsNaN(bonus) || float.IsInfinity(bonus) || bonus < 0f) bonus = 0f;
                    else if (bonus > (float)XiuXianConfig.PillBreakthroughBonusMax) bonus = (float)XiuXianConfig.PillBreakthroughBonusMax;
                    sb.Append(",\"breakthroughBonus\":").Append(bonus.ToString("R", CultureInfo.InvariantCulture));
                    sb.Append(",\"pillsTaken\":").Append(e.pillsTaken < 0 ? 0 : e.pillsTaken);
                    int devDays = e.qiDeviationDays;
                    if (devDays < 0) devDays = 0;
                    else if (devDays > 720) devDays = 720;
                    sb.Append(",\"qiDeviationDays\":").Append(devDays);
                    sb.Append(",\"artifactMask\":").Append(e.artifactMask < 0 ? 0 : (e.artifactMask > 7 ? 7 : e.artifactMask));
                    sb.Append(",\"ascended\":").Append(e.ascended ? "true" : "false");
                    sb.Append(",\"masterActorId\":").Append(e.masterActorId > 0 ? e.masterActorId : 0);
                    sb.Append(",\"sectJoinDay\":").Append(e.sectJoinDay > 0 ? e.sectJoinDay : 0);
                    sb.Append(",\"guaranteedBreakthrough\":").Append(e.guaranteedBreakthrough ? "true" : "false");
                    sb.Append('}');
                }
            }
            sb.Append("]}");
            return sb.ToString();
        }

        private static void AppendJsonString(StringBuilder pSb, string pValue)
        {
            pSb.Append('"');
            string s = pValue ?? "";
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                switch (c)
                {
                    case '"': pSb.Append("\\\""); break;
                    case '\\': pSb.Append("\\\\"); break;
                    case '\b': pSb.Append("\\b"); break;
                    case '\f': pSb.Append("\\f"); break;
                    case '\n': pSb.Append("\\n"); break;
                    case '\r': pSb.Append("\\r"); break;
                    case '\t': pSb.Append("\\t"); break;
                    default:
                        if (c < 0x20)
                        {
                            pSb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            pSb.Append(c);
                        }
                        break;
                }
            }
            pSb.Append('"');
        }

        // ---- 手動 JSON 讀取（與手動序列化對稱，支援舊版 JsonUtility 輸出格式） ----

        private static void SkipWs(string pRaw, ref int pIndex)
        {
            while (pIndex < pRaw.Length && char.IsWhiteSpace(pRaw[pIndex]))
            {
                pIndex++;
            }
        }

        private static bool TryReadJsonString(string pRaw, ref int pIndex, out string pValue)
        {
            pValue = "";
            if (pIndex >= pRaw.Length || pRaw[pIndex] != '"')
            {
                return false;
            }
            pIndex++;
            var sb = new StringBuilder();
            while (pIndex < pRaw.Length)
            {
                char c = pRaw[pIndex++];
                if (c == '"')
                {
                    pValue = sb.ToString();
                    return true;
                }
                if (c != '\\')
                {
                    sb.Append(c);
                    continue;
                }
                if (pIndex >= pRaw.Length)
                {
                    return false;
                }
                char esc = pRaw[pIndex++];
                switch (esc)
                {
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u':
                        if (pIndex + 4 > pRaw.Length)
                        {
                            return false;
                        }
                        int code;
                        if (!int.TryParse(pRaw.Substring(pIndex, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code))
                        {
                            return false;
                        }
                        sb.Append((char)code);
                        pIndex += 4;
                        break;
                    default:
                        return false;
                }
            }
            return false;
        }

        private static bool SkipJsonValue(string pRaw, ref int pIndex)
        {
            SkipWs(pRaw, ref pIndex);
            if (pIndex >= pRaw.Length)
            {
                return false;
            }
            char c = pRaw[pIndex];
            if (c == '"')
            {
                string ignored;
                return TryReadJsonString(pRaw, ref pIndex, out ignored);
            }
            if (c == '{' || c == '[')
            {
                int depth = 0;
                while (pIndex < pRaw.Length)
                {
                    char ch = pRaw[pIndex];
                    if (ch == '"')
                    {
                        string ignored;
                        if (!TryReadJsonString(pRaw, ref pIndex, out ignored))
                        {
                            return false;
                        }
                        continue;
                    }
                    if (ch == '{' || ch == '[')
                    {
                        depth++;
                    }
                    else if (ch == '}' || ch == ']')
                    {
                        depth--;
                        if (depth == 0)
                        {
                            pIndex++;
                            return true;
                        }
                    }
                    pIndex++;
                }
                return false;
            }
            while (pIndex < pRaw.Length && pRaw[pIndex] != ',' && pRaw[pIndex] != '}' && pRaw[pIndex] != ']' && !char.IsWhiteSpace(pRaw[pIndex]))
            {
                pIndex++;
            }
            return true;
        }

        /// <summary>手動解析 {"version":1,"entries":[...]}；任何解析失敗回 false（呼叫端再走 JsonUtility／空表）。</summary>
        private static bool TryParseTableManually(string pRaw, out SideTableSaveData pData)
        {
            pData = null;
            if (string.IsNullOrEmpty(pRaw))
            {
                return false;
            }
            int i = 0;
            SkipWs(pRaw, ref i);
            if (i >= pRaw.Length || pRaw[i] != '{')
            {
                return false;
            }
            i++;
            SideTableSaveData result = new SideTableSaveData();
            result.version = SchemaVersion;
            result.entries = new List<CultivatorData>();
            bool sawEntries = false;
            while (i < pRaw.Length)
            {
                SkipWs(pRaw, ref i);
                if (i >= pRaw.Length)
                {
                    break;
                }
                if (pRaw[i] == '}')
                {
                    i++;
                    break;
                }
                if (pRaw[i] == ',')
                {
                    i++;
                    continue;
                }
                string key;
                if (!TryReadJsonString(pRaw, ref i, out key))
                {
                    return false;
                }
                SkipWs(pRaw, ref i);
                if (i >= pRaw.Length || pRaw[i] != ':')
                {
                    return false;
                }
                i++;
                SkipWs(pRaw, ref i);
                if (key == "version")
                {
                    int start = i;
                    while (i < pRaw.Length && pRaw[i] != ',' && pRaw[i] != '}' && !char.IsWhiteSpace(pRaw[i]))
                    {
                        i++;
                    }
                    int ver;
                    if (int.TryParse(pRaw.Substring(start, i - start), NumberStyles.Integer, CultureInfo.InvariantCulture, out ver))
                    {
                        result.version = ver;
                    }
                }
                else if (key == "entries")
                {
                    sawEntries = true;
                    if (i >= pRaw.Length || pRaw[i] != '[')
                    {
                        SkipJsonValue(pRaw, ref i);
                        continue;
                    }
                    i++;
                    while (i < pRaw.Length)
                    {
                        SkipWs(pRaw, ref i);
                        if (i >= pRaw.Length)
                        {
                            return false;
                        }
                        if (pRaw[i] == ']')
                        {
                            i++;
                            break;
                        }
                        if (pRaw[i] == ',')
                        {
                            i++;
                            continue;
                        }
                        if (pRaw[i] != '{')
                        {
                            SkipJsonValue(pRaw, ref i);
                            continue;
                        }
                        i++;
                        CultivatorData e = new CultivatorData();
                        while (i < pRaw.Length)
                        {
                            SkipWs(pRaw, ref i);
                            if (i >= pRaw.Length)
                            {
                                return false;
                            }
                            if (pRaw[i] == ',')
                            {
                                i++;
                                continue;
                            }
                            if (pRaw[i] == '}')
                            {
                                i++;
                                break;
                            }
                            string field;
                            if (!TryReadJsonString(pRaw, ref i, out field))
                            {
                                return false;
                            }
                            SkipWs(pRaw, ref i);
                            if (i >= pRaw.Length || pRaw[i] != ':')
                            {
                                return false;
                            }
                            i++;
                            SkipWs(pRaw, ref i);
                            if (i < pRaw.Length && pRaw[i] == '"')
                            {
                                string sv;
                                if (!TryReadJsonString(pRaw, ref i, out sv))
                                {
                                    return false;
                                }
                                if (field == "rootId") e.rootId = sv;
                                else if (field == "realmId") e.realmId = sv;
                            }
                            else
                            {
                                int start = i;
                                while (i < pRaw.Length && pRaw[i] != ',' && pRaw[i] != '}' && !char.IsWhiteSpace(pRaw[i]))
                                {
                                    i++;
                                }
                                string tok = pRaw.Substring(start, i - start);
                                if (field == "actorId")
                                {
                                    long id;
                                    long.TryParse(tok, NumberStyles.Integer, CultureInfo.InvariantCulture, out id);
                                    e.actorId = id;
                                }
                                else if (field == "rootTier")
                                {
                                    int v;
                                    int.TryParse(tok, NumberStyles.Integer, CultureInfo.InvariantCulture, out v);
                                    e.rootTier = v;
                                }
                                else if (field == "elementMask")
                                {
                                    int v;
                                    int.TryParse(tok, NumberStyles.Integer, CultureInfo.InvariantCulture, out v);
                                    e.elementMask = v;
                                }
                                else if (field == "cultivation")
                                {
                                    double v;
                                    double.TryParse(tok, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
                                    e.cultivation = v;
                                }
                                else if (field == "breakthroughBonus")
                                {
                                    float v;
                                    float.TryParse(tok, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
                                    e.breakthroughBonus = v;
                                }
                                else if (field == "pillsTaken")
                                {
                                    int v;
                                    int.TryParse(tok, NumberStyles.Integer, CultureInfo.InvariantCulture, out v);
                                    e.pillsTaken = v;
                                }
                                else if (field == "qiDeviationDays")
                                {
                                    int v;
                                    int.TryParse(tok, NumberStyles.Integer, CultureInfo.InvariantCulture, out v);
                                    e.qiDeviationDays = v;
                                }
                                else if (field == "artifactMask")
                                {
                                    int v;
                                    int.TryParse(tok, NumberStyles.Integer, CultureInfo.InvariantCulture, out v);
                                    e.artifactMask = v;
                                }
                                else if (field == "ascended")
                                {
                                    e.ascended = string.Equals(tok, "true", StringComparison.OrdinalIgnoreCase);
                                }
                                else if (field == "masterActorId")
                                {
                                    long v;
                                    long.TryParse(tok, NumberStyles.Integer, CultureInfo.InvariantCulture, out v);
                                    e.masterActorId = v > 0 ? v : 0;
                                }
                                else if (field == "sectJoinDay")
                                {
                                    long v;
                                    long.TryParse(tok, NumberStyles.Integer, CultureInfo.InvariantCulture, out v);
                                    e.sectJoinDay = v > 0 ? v : 0;
                                }
                                else if (field == "guaranteedBreakthrough")
                                {
                                    e.guaranteedBreakthrough = string.Equals(tok, "true", StringComparison.OrdinalIgnoreCase);
                                }
                            }
                        }
                        result.entries.Add(e);
                    }
                }
                else
                {
                    if (!SkipJsonValue(pRaw, ref i))
                    {
                        return false;
                    }
                }
            }
            if (!sawEntries)
            {
                return false;
            }
            pData = result;
            return true;
        }

        // ------------------------------------------------------------------
        // 側表：讀（清理流程）
        // ------------------------------------------------------------------

        /// <summary>
        /// 讀取並清理側表。永遠回傳非 null 的資料：
        ///   - 沒有資料（舊檔）→ 空表、version = SchemaVersion
        ///   - JSON 壞掉 → 記錄警告、回空表
        ///   - 缺欄位 → 逐筆補預設（rootId=""、realmId=凡人、cultivation=0）
        ///   - 未知 rootId/realmId、非法值、重複 actorId → 清掉或修正
        /// </summary>
        public static SideTableSaveData LoadTable(MapBox pWorld)
        {
            SideTableSaveData result = new SideTableSaveData();
            result.version = SchemaVersion;
            result.entries = new List<CultivatorData>();

            string raw = ReadCustomString(pWorld, Keys.SaveSideTable);
            if (string.IsNullOrEmpty(raw))
            {
                return result; // 舊檔／新世界：正常，不是錯誤
            }

            SideTableSaveData parsed = null;
            if (!TryParseTableManually(raw, out parsed))
            {
                try
                {
                    parsed = JsonUtility.FromJson<SideTableSaveData>(raw);
                }
                catch (Exception e)
                {
                    ModClass.LogWarning("[SaveSystem] 側表 JSON 解析失敗，視為空表（原長度=" + raw.Length + "）：" + e.Message);
                    return result;
                }
            }
            if (parsed != null && parsed.entries != null && parsed.entries.Count > 0)
            {
                ModClass.LogInfo("[SaveSystem] 側表解析：筆數=" + parsed.entries.Count + "（來源=" +
                    (raw.Contains("\"entries\"") ? "JSON entries" : "未知") + "，長度=" + raw.Length + "）");
            }

            if (parsed == null)
            {
                return result;
            }

            int fromVersion = parsed.version;
            if (fromVersion > SchemaVersion)
            {
                ModClass.LogWarning("[SaveSystem] 側表版本 " + fromVersion + " 比模組認得的 " + SchemaVersion + " 新，將盡力讀取");
            }
            else if (fromVersion < SchemaVersion)
            {
                ModClass.LogInfo("[SaveSystem] 側表版本 " + fromVersion + " → 以 v" + SchemaVersion + " 規則讀取（缺欄位補預設）");
            }

            if (parsed.entries == null)
            {
                return result;
            }

            int dropped = 0;
            int fixedCount = 0;
            var seen = new HashSet<long>();
            for (int i = 0; i < parsed.entries.Count; i++)
            {
                CultivatorData src = parsed.entries[i];
                if (src == null)
                {
                    dropped++;
                    continue;
                }
                if (src.actorId <= 0)
                {
                    dropped++;
                    continue;
                }
                if (!seen.Add(src.actorId))
                {
                    dropped++; // 重複 actorId：留第一筆
                    continue;
                }
                string note;
                CultivatorData clean = SanitizeEntry(src, out note);
                if (clean == null)
                {
                    dropped++;
                    continue;
                }
                if (!string.IsNullOrEmpty(note))
                {
                    fixedCount++;
                    if (fixedCount <= 5)
                    {
                        ModClass.LogInfo("[SaveSystem] 側表清理 actorId=" + clean.actorId + "：" + note);
                    }
                }
                result.entries.Add(clean);
            }

            result.version = SchemaVersion;
            if (dropped > 0 || fixedCount > 0)
            {
                ModClass.LogInfo("[SaveSystem] 側表清理完成：讀入 " + parsed.entries.Count + " 筆 → 保留 " + result.entries.Count +
                    " 筆（丟棄 " + dropped + "、修正 " + fixedCount + "）");
            }
            return result;
        }

        /// <summary>單筆清理：回傳新的乾淨資料；無法救（actorId 非法）回 null。</summary>
        public static CultivatorData SanitizeEntry(CultivatorData pSrc, out string pNote)
        {
            pNote = "";
            if (pSrc == null || pSrc.actorId <= 0)
            {
                return null;
            }
            var dst = new CultivatorData();
            dst.actorId = pSrc.actorId;

            // ---- 靈根 ----
            string rootId = pSrc.rootId ?? "";
            RootDef rootDef = RootTable.Get(rootId);
            if (rootDef == null)
            {
                if (!string.IsNullOrEmpty(rootId))
                {
                    pNote += "未知靈根[" + rootId + "]→無靈根；";
                }
                rootId = "";
            }
            if (string.IsNullOrEmpty(rootId))
            {
                dst.rootId = "";
                dst.rootTier = (int)RootTier.None;
                dst.elementMask = 0;
            }
            else
            {
                int normalizedMask = RootTable.NormalizeMask(rootDef, pSrc.elementMask);
                if (normalizedMask != pSrc.elementMask || (int)rootDef.Tier != pSrc.rootTier)
                {
                    pNote += "靈根欄位正規化（tier " + pSrc.rootTier + "→" + (int)rootDef.Tier + "、mask " + pSrc.elementMask + "→" + normalizedMask + "）；";
                }
                dst.rootId = rootDef.Id;
                dst.rootTier = (int)rootDef.Tier;
                dst.elementMask = normalizedMask;
            }

            // ---- 境界 ----
            RealmDef realm = RealmTable.GetById(pSrc.realmId);
            if (realm == null)
            {
                if (!string.IsNullOrEmpty(pSrc.realmId))
                {
                    pNote += "未知境界[" + pSrc.realmId + "]→凡人；";
                }
                realm = RealmTable.Get(RealmTable.MortalIndex);
            }
            dst.realmId = realm.Id;

            // ---- 修為 ----
            double cult = pSrc.cultivation;
            if (double.IsNaN(cult) || double.IsInfinity(cult) || cult < 0.0)
            {
                pNote += "修為非法[" + pSrc.cultivation + "]→0；";
                cult = 0.0;
            }
            else if (cult > 1e15)
            {
                pNote += "修為超出上限→夾到 1e15；";
                cult = 1e15;
            }
            dst.cultivation = cult;

            // ---- P3 丹藥／走火入魔／法器／飛升 ----
            float bonus = pSrc.breakthroughBonus;
            if (float.IsNaN(bonus) || float.IsInfinity(bonus) || bonus < 0f)
            {
                if (bonus != 0f) pNote += "丹藥加成非法→0；";
                bonus = 0f;
            }
            else if (bonus > (float)XiuXianConfig.PillBreakthroughBonusMax)
            {
                pNote += "丹藥加成超上限→夾到上限；";
                bonus = (float)XiuXianConfig.PillBreakthroughBonusMax;
            }
            dst.breakthroughBonus = bonus;

            int pills = pSrc.pillsTaken;
            if (pills < 0) { pills = 0; pNote += "丹藥計數非法→0；"; }
            else if (pills > 9999) { pills = 9999; }
            dst.pillsTaken = pills;

            int devDays = pSrc.qiDeviationDays;
            if (devDays < 0) { devDays = 0; pNote += "走火入魔日數非法→0；"; }
            else if (devDays > 720) { devDays = 720; }
            dst.qiDeviationDays = devDays;

            int artifactMask = pSrc.artifactMask;
            if (artifactMask < 0) { artifactMask = 0; }
            else if (artifactMask > 7) { artifactMask = 7; pNote += "法器 bitmask 超範圍→夾到 7；"; }
            dst.artifactMask = artifactMask;

            bool ascended = pSrc.ascended && realm.Index >= RealmTable.MaxIndex;
            if (pSrc.ascended && !ascended)
            {
                pNote += "非大乘卻標記飛升→清除；";
            }
            dst.ascended = ascended;

            // ---- P4：師徒／入宗日／仙緣 ----
            dst.masterActorId = pSrc.masterActorId > 0 ? pSrc.masterActorId : 0;
            dst.sectJoinDay = pSrc.sectJoinDay > 0 ? pSrc.sectJoinDay : 0;
            dst.guaranteedBreakthrough = pSrc.guaranteedBreakthrough;

            return dst;
        }
    }
}