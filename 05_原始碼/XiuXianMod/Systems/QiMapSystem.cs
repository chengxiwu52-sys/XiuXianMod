using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using XiuXianMod.Core;
using XiuXianMod.Data;

namespace XiuXianMod.Systems
{
    /// <summary>
    /// P2 靈氣地圖（定稿 §2.4-2／§3.2）：
    ///   - 每格一份 float 靈氣（0–100），另有每格「基底上限」、地表/靈脈/靈草/洞天福地/靈石礦標記。
    ///   - 開局依地形給基底（森林/山地高、沙漠/雪原低），再用種子＋Perlin 噪聲生成 3–6 條靈脈（沿線 82–100）。
    ///   - 每遊戲日只更新 1/8 陸地格（8 日一輪）：靈氣恢復到基底、鄰格擴散；靈氣潮汐關閉時不做恢復與擴散（只耗不補）。
    ///   - 靈草：高靈氣格低機率長出，該格靈氣永久 +QiGrassBonus（只加不隨消耗扣）。
    ///   - 洞天福地：每年重掃，連續高靈氣（≥ 門檻、≥ 最小面積）的區域標記，打坐速度加成最高。
    ///   - 靈石礦：靈脈格上低機率標記（P2 先做資料標記，實際礦物建築 P3 再放）。
    ///   - 存檔：整張量化陣列 GZip＋Base64 寫進 MapStats.custom_data（每 30 遊戲日／神力操作時寫回）。
    /// 所有公開查詢在未初始化時回傳 P1b 常數 QiDevValue（50），不讓呼叫端崩潰。
    /// </summary>
    public static class QiMapSystem
    {
        private const string SaveTag = "qimap_v1";
        private const byte FlagVein = 1;
        private const byte FlagGrass = 2;
        private const byte FlagBlessed = 4;
        private const byte FlagOre = 8;

        private static MapBox _worldRef;
        private static int _width;
        private static int _height;
        private static int _count;
        private static float[] _qi;      // 目前靈氣（不含靈草永久加成）
        private static float[] _cap;     // 恢復目標（地形＋靈脈）
        private static byte[] _flags;    // bit flags
        private static byte[] _land;     // 1＝陸地（可修煉/可更新）
        private static int[] _landIndices;
        private static bool _initialized;
        private static bool _qiTide = true;
        private static uint _rngState;
        private static int _sliceCursor;
        private static int _lastYear = -1;
        private static int _generatedVeinCount;
        private static int _blessedSiteCount;
        private static int _daysSinceSave;
        private static int _saveCount;
        private static int _loadCount;
        private static int _generateCount;
        private static int _grassLogs;
        private static int _veinTiles;
        private static int _grassTiles;
        private static int _blessedTiles;
        private static int _oreTiles;
        private static float _averageQi;
        private static double _landQiSum;
        private static double _totalConsumed;
        private static double _totalReturned;

        public static bool Ready { get { return _initialized; } }
        public static bool QiTideEnabled { get { return _qiTide; } }
        public static int Width { get { return _width; } }
        public static int Height { get { return _height; } }
        public static int VeinTiles { get { return _veinTiles; } }
        public static int GrassTiles { get { return _grassTiles; } }
        public static int BlessedTiles { get { return _blessedTiles; } }
        public static int OreTiles { get { return _oreTiles; } }
        public static float AverageQi { get { return _averageQi; } }
        public static int SaveCount { get { return _saveCount; } }
        public static int LoadCount { get { return _loadCount; } }

        // ------------------------------------------------------------------
        // 生命週期
        // ------------------------------------------------------------------

        public static void Init()
        {
            ClearState();
            ModClass.LogInfo("[QiMap] 靈氣地圖模組初始化完成（等待世界就緒）");
        }

        /// <summary>世界清除／重新載入時呼叫（SideTableSystem）：丟掉舊世界地圖，下次模擬時重新讀檔或生成。</summary>
        public static void OnWorldReset(string pReason)
        {
            bool hadState = _initialized || _width > 0;
            ClearState();
            if (hadState)
            {
                ModClass.LogInfo("[QiMap] 世界重置（" + pReason + "）→ 已清空靈氣地圖快取，等待重新載入");
            }
        }

        private static void ClearState()
        {
            _worldRef = null;
            _width = 0;
            _height = 0;
            _count = 0;
            _qi = null;
            _cap = null;
            _flags = null;
            _land = null;
            _landIndices = null;
            _initialized = false;
            _qiTide = true;
            _rngState = 0u;
            _sliceCursor = 0;
            _lastYear = -1;
            _generatedVeinCount = 0;
            _blessedSiteCount = 0;
            _daysSinceSave = 0;
            _saveCount = 0;
            _loadCount = 0;
            _generateCount = 0;
            _grassLogs = 0;
            _veinTiles = 0;
            _grassTiles = 0;
            _blessedTiles = 0;
            _oreTiles = 0;
            _averageQi = 0f;
            _landQiSum = 0.0;
            _totalConsumed = 0.0;
            _totalReturned = 0.0;
        }

        /// <summary>確保目前世界的靈氣地圖已載入或生成；成功回 true。每幀可呼叫（已初始化時只是幾個欄位比對）。</summary>
        public static bool EnsureInitialized(MapBox pWorld)
        {
            try
            {
                if (pWorld == null || MapBox.width <= 0 || MapBox.height <= 0 || pWorld.tiles_map == null)
                {
                    return false;
                }
                if (_initialized && ReferenceEquals(_worldRef, pWorld) && _width == MapBox.width && _height == MapBox.height)
                {
                    return true;
                }
                if (_initialized || _width > 0)
                {
                    OnWorldReset("dimensions-or-world-changed");
                }
                return Initialize(pWorld);
            }
            catch (Exception e)
            {
                ModClass.LogError("[QiMap] EnsureInitialized 例外：" + e);
                return false;
            }
        }

        private static bool Initialize(MapBox pWorld)
        {
            int w = MapBox.width;
            int h = MapBox.height;
            if (w <= 0 || h <= 0)
            {
                return false;
            }
            _worldRef = pWorld;
            _width = w;
            _height = h;
            _count = w * h;
            _qi = new float[_count];
            _cap = new float[_count];
            _flags = new byte[_count];
            _land = new byte[_count];

            int seed = 0;
            try { seed = MapBox.current_world_seed_id; } catch { seed = 0; }
            _rngState = unchecked((uint)seed * 2654435761u + 1013904223u);
            if (_rngState == 0u)
            {
                _rngState = 0x6D2B79F5u;
            }

            // 1) 先標出陸地（靈氣只存在/更新於陸地；水域固定 0）
            int landCount = 0;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    WorldTile tile = null;
                    try { tile = pWorld.tiles_map[x, y]; } catch { tile = null; }
                    if (IsLand(tile))
                    {
                        _land[y * w + x] = 1;
                        landCount++;
                    }
                }
            }
            BuildLandIndices(landCount);

            // 2) 靈氣潮汐世界法則（存在 MapStats.custom_data；缺省預設開）
            string law = SaveSystem.ReadCustomString(pWorld, Keys.SaveQiTide);
            _qiTide = string.IsNullOrEmpty(law) || law != "0";

            // 3) 先試讀存檔；沒有或壞掉才依地形＋噪聲生成
            bool loaded = TryLoadMap(pWorld);
            if (!loaded)
            {
                GenerateNewMap(pWorld);
                _generateCount++;
            }
            else
            {
                _loadCount++;
            }

            _sliceCursor = 0;
            _lastYear = -1;
            _daysSinceSave = 0;
            RecountFlags();
            RecomputeBlessed();
            _initialized = true;

            ModClass.LogInfo("[QiMap] 世界就緒：" + w + "x" + h + " 陸地=" + _landIndices.Length +
                " 來源=" + (loaded ? "存檔讀取" : "新生成") +
                (loaded ? "" : "（靈脈條數=" + _generatedVeinCount + "、福地站點=" + _blessedSiteCount + "）") +
                " 潮汐=" + (_qiTide ? "開" : "關") + "｜" + DebugSummary());
            return true;
        }

        private static void BuildLandIndices(int pLandCount)
        {
            _landIndices = new int[pLandCount];
            int k = 0;
            for (int i = 0; i < _count; i++)
            {
                if (_land[i] != 0 && k < _landIndices.Length)
                {
                    _landIndices[k++] = i;
                }
            }
        }

        // ------------------------------------------------------------------
        // 地形 → 靈氣基底
        // ------------------------------------------------------------------

        private static bool IsLand(WorldTile pTile)
        {
            if (pTile == null || pTile.main_type == null)
            {
                return false;
            }
            TileType mt = pTile.main_type;
            if (mt.liquid || mt.ocean)
            {
                return false;
            }
            string id = (mt.id ?? "").ToLowerInvariant();
            if (id.Contains("ocean") || id.Contains("water") || id.Contains("lava") || id.Contains("deep") || id.Contains("pit"))
            {
                return false;
            }
            return true;
        }

        private static float TerrainBase(WorldTile pTile)
        {
            if (!IsLand(pTile))
            {
                return 0f;
            }
            TileType mt = pTile.main_type;
            string id = (mt.id ?? "").ToLowerInvariant();
            string biome = "";
            try
            {
                string biomeId = mt.biome_id ?? "";
                biome = biomeId.ToLowerInvariant();
                if (biome.Length == 0)
                {
                    BiomeAsset ba = pTile.getBiome();
                    if (ba != null && ba.id != null)
                    {
                        biome = ba.id.ToLowerInvariant();
                    }
                }
            }
            catch { biome = ""; }

            if (mt.mountains || mt.summit || id.Contains("mountain") || id.Contains("summit"))
            {
                return 72f;
            }
            if (id.Contains("snow") || id.Contains("ice") || id.Contains("permafrost") || id.Contains("frozen") || biome.Contains("permafrost"))
            {
                return 10f;
            }
            if (mt.sand || id.Contains("desert") || id.Contains("sand") || biome.Contains("desert"))
            {
                return 15f;
            }
            if (mt.rocks || id.Contains("rock") || id.Contains("hill") || id.Contains("stone") || biome.Contains("rocklands"))
            {
                return 62f;
            }
            if (id.Contains("crystal") || biome.Contains("crystal") || biome.Contains("celestial") || biome.Contains("enchanted"))
            {
                return 65f;
            }
            if (id.Contains("infernal") || biome.Contains("infernal") || id.Contains("wasteland") || biome.Contains("wasteland"))
            {
                return 18f;
            }
            if (id.Contains("forest") || id.Contains("jungle") || id.Contains("swamp") || id.Contains("birch") || id.Contains("maple") ||
                biome.Contains("jungle") || biome.Contains("swamp") || biome.Contains("enchanted") || biome.Contains("mushroom"))
            {
                return 58f;
            }
            if (mt.grass || mt.soil || id.Contains("grass") || id.Contains("soil") || id.Contains("field") || id.Contains("savanna") ||
                biome.Contains("savanna") || biome.Contains("green"))
            {
                return 50f;
            }
            return 42f;
        }

        // ------------------------------------------------------------------
        // 新地圖生成
        // ------------------------------------------------------------------

        private static void GenerateNewMap(MapBox pWorld)
        {
            int w = _width;
            int h = _height;
            int seed = 0;
            try { seed = MapBox.current_world_seed_id; } catch { seed = 0; }
            float seedOffX = (seed % 997) * 0.173f + 11.3f;
            float seedOffY = ((seed / 997) % 991) * 0.131f + 7.7f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (_land[i] == 0)
                    {
                        _cap[i] = 0f;
                        _qi[i] = 0f;
                        _flags[i] = 0;
                        continue;
                    }
                    WorldTile tile = null;
                    try { tile = pWorld.tiles_map[x, y]; } catch { tile = null; }
                    float baseVal = TerrainBase(tile);
                    float noise = Mathf.PerlinNoise((x + seedOffX) * 0.045f, (y + seedOffY) * 0.045f);
                    baseVal += (noise - 0.5f) * 12f;
                    if (baseVal < 6f) baseVal = 6f;
                    if (baseVal > 80f) baseVal = 80f;
                    _cap[i] = baseVal;
                    _qi[i] = baseVal;
                    _flags[i] = 0;
                }
            }

            _generatedVeinCount = XiuXianConfig.QiVeinMin +
                (int)(NextUInt() % (uint)(XiuXianConfig.QiVeinMax - XiuXianConfig.QiVeinMin + 1));
            for (int v = 0; v < _generatedVeinCount; v++)
            {
                GenerateVein(v);
            }
            GenerateBlessedSites();
        }

        /// <summary>
        /// 生成 3–5 處洞天福地站點（曼哈頓半徑 2、13 格菱形、cap 固定 100）。
        /// 與靈脈分開：靈脈只是高靈氣通道，洞天福地才是稀少、可遇不可求的打坐聖地。
        /// </summary>
        private static void GenerateBlessedSites()
        {
            _blessedSiteCount = 0;
            int w = _width;
            int h = _height;
            int minSites = XiuXianConfig.QiBlessedSiteMin;
            int maxSites = XiuXianConfig.QiBlessedSiteMax;
            int target = minSites + (int)(NextUInt() % (uint)Math.Max(1, maxSites - minSites + 1));
            int r = XiuXianConfig.QiBlessedSiteRadius;
            int margin = r + 2;
            var centers = new List<int>();
            var cells = new List<int>();
            int attempts = 0;
            while (_blessedSiteCount < target && attempts < 400)
            {
                attempts++;
                if (w <= margin * 2 || h <= margin * 2)
                {
                    break;
                }
                int cx = margin + (int)(NextUInt() % (uint)(w - margin * 2));
                int cy = margin + (int)(NextUInt() % (uint)(h - margin * 2));
                int ci = cy * w + cx;
                if (_land[ci] == 0)
                {
                    continue;
                }
                bool tooClose = false;
                for (int k = 0; k < centers.Count; k++)
                {
                    int ox = centers[k] % w;
                    int oy = centers[k] / w;
                    if (Math.Abs(ox - cx) + Math.Abs(oy - cy) < r * 4)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (tooClose)
                {
                    continue;
                }
                cells.Clear();
                for (int dy = -r; dy <= r; dy++)
                {
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Math.Abs(dx) + Math.Abs(dy) > r)
                        {
                            continue;
                        }
                        int x = cx + dx;
                        int y = cy + dy;
                        if (x < 0 || x >= w || y < 0 || y >= h)
                        {
                            continue;
                        }
                        int idx = y * w + x;
                        if (_land[idx] != 0)
                        {
                            cells.Add(idx);
                        }
                    }
                }
                if (cells.Count < XiuXianConfig.QiBlessedMinTiles)
                {
                    continue;
                }
                for (int k = 0; k < cells.Count; k++)
                {
                    int idx = cells[k];
                    _cap[idx] = 100f;
                    _qi[idx] = 100f;
                }
                centers.Add(ci);
                _blessedSiteCount++;
            }
        }

        private static void GenerateVein(int pVeinIndex)
        {
            bool horizontal = (NextUInt() & 1u) == 0u;
            int span = horizontal ? _width : _height;
            int crossSize = horizontal ? _height : _width;
            if (span < 3 || crossSize < 3)
            {
                return;
            }
            float phase = NextFloat() * 997f + pVeinIndex * 13.7f;
            float freq = 0.010f + NextFloat() * 0.014f;
            float amp = 0.10f + NextFloat() * 0.12f; // 佔跨度的比例
            float baseCross = (0.12f + NextFloat() * 0.76f) * crossSize;

            for (int t = 0; t < span; t++)
            {
                float n = Mathf.PerlinNoise(phase + t * freq, phase * 0.31f + pVeinIndex * 7.3f);
                float cross = baseCross + (n - 0.5f) * 2f * amp * crossSize + (NextFloat() - 0.5f) * 1.2f;
                int c = (int)Math.Round(cross);
                for (int d = -1; d <= 1; d++)
                {
                    int cc = c + d;
                    if (cc < 0 || cc >= crossSize)
                    {
                        continue;
                    }
                    int x = horizontal ? t : cc;
                    int y = horizontal ? cc : t;
                    if (x < 0 || x >= _width || y < 0 || y >= _height)
                    {
                        continue;
                    }
                    int idx = y * _width + x;
                    if (_land[idx] == 0)
                    {
                        continue;
                    }
                    float val = 87f + NextFloat() * 13f - Math.Abs(d) * 4f;
                    if (val > 100f) val = 100f;
                    if (val > _cap[idx])
                    {
                        _cap[idx] = val;
                        _qi[idx] = val;
                    }
                    _flags[idx] |= FlagVein;
                    if ((NextUInt() % 1000u) < 8u)
                    {
                        _flags[idx] |= FlagOre;
                    }
                }
            }
        }

        // ------------------------------------------------------------------
        // 每遊戲日更新（分 8 批；靈氣潮汐關閉時不恢復、不擴散）
        // ------------------------------------------------------------------

        public static void OnGameDay(MapBox pWorld, double pElapsedDays, int pYear)
        {
            if (!_initialized || !ReferenceEquals(_worldRef, pWorld))
            {
                return;
            }
            if (pYear != _lastYear)
            {
                _lastYear = pYear;
                RecomputeBlessed();
                RecountFlags();
            }

            double days = pElapsedDays;
            if (double.IsNaN(days) || double.IsInfinity(days) || days <= 0.0)
            {
                days = 1.0;
            }
            if (days > XiuXianConfig.MaxCatchupGameDays)
            {
                days = XiuXianConfig.MaxCatchupGameDays;
            }
            int daySteps = Math.Max(1, (int)Math.Round(days));

            if (_qiTide && _landIndices != null && _landIndices.Length > 0)
            {
                int n = _landIndices.Length;
                int start = (_sliceCursor * n) / 8;
                int end = ((_sliceCursor + 1) * n) / 8;
                _sliceCursor = (_sliceCursor + 1) % 8;
                float rec = XiuXianConfig.QiRecoveryPerGameDay * 8f * (float)days;
                ProcessSlice(start, end, rec);
                // 不在每日重掃全部旗標（維持每遊戲日耗時穩定）：_grassTiles 已在 ProcessSlice 增量維護，
                // 平均靈氣與其他旗標計數只在年結（上方）／神力操作／存讀時重算。
            }

            _daysSinceSave += daySteps;
            if (_daysSinceSave >= XiuXianConfig.QiSaveIntervalGameDays)
            {
                _daysSinceSave = 0;
                SaveNow(false, "interval");
            }
        }

        private static void ProcessSlice(int pStart, int pEnd, float pRecovery)
        {
            int w = _width;
            int h = _height;
            int grassMax = (int)(_landIndices.Length * XiuXianConfig.QiGrassMaxRatio);
            float diffRate = XiuXianConfig.QiDiffusionRatePerVisit;
            double consumeGrassChance = XiuXianConfig.QiGrassSpawnChancePerVisit;
            float grassMinQi = XiuXianConfig.QiGrassSpawnMin;
            for (int k = pStart; k < pEnd; k++)
            {
                int i = _landIndices[k];
                int x = i % w;
                int y = i / w;
                float beforeQi = _qi[i];
                float grassBonus = (_flags[i] & FlagGrass) != 0 ? XiuXianConfig.QiGrassBonus : 0f;
                float effBefore = beforeQi + grassBonus;
                if (effBefore > 100f) effBefore = 100f;

                float cur = _qi[i];
                float cap = _cap[i];
                if (cur < cap)
                {
                    cur += pRecovery;
                    if (cur > cap) cur = cap;
                }
                else if (cur > cap)
                {
                    // 被擴散推高的部分慢慢回到基底，避免靈氣無限擴散到整張圖
                    cur -= pRecovery * 0.5f;
                    if (cur < cap) cur = cap;
                }

                float sum = 0f;
                int n = 0;
                if (x > 0) { sum += _qi[i - 1]; n++; }
                if (x + 1 < w) { sum += _qi[i + 1]; n++; }
                if (y > 0) { sum += _qi[i - w]; n++; }
                if (y + 1 < h) { sum += _qi[i + w]; n++; }
                // 洞天福地（cap=100）是固定靈氣核心，不參與向外擴散衰減，避免站點邊界逐年被周邊地形吸走。
                if (n > 0 && cap < 99.5f)
                {
                    float avg = sum / n;
                    cur += (avg - cur) * diffRate;
                }
                if (cur < 0f) cur = 0f;
                if (cur > 100f) cur = 100f;
                _qi[i] = cur;

                if ((_flags[i] & FlagGrass) == 0 && _grassTiles < grassMax && cur >= grassMinQi && NextFloat() < consumeGrassChance)
                {
                    _flags[i] |= FlagGrass;
                    _grassTiles++;
                    _grassLogs++;
                    if (_grassLogs <= 10)
                    {
                        ModClass.LogInfo("[QiMap] 靈草生長：座標=(" + x + "," + y + ") 該格靈氣=" + cur.ToString("0.0") +
                            " 永久加成=+" + XiuXianConfig.QiGrassBonus.ToString("0.#") + " 目前靈草格=" + _grassTiles);
                    }
                }
                float grassBonusAfter = (_flags[i] & FlagGrass) != 0 ? XiuXianConfig.QiGrassBonus : grassBonus;
                float effAfter = cur + grassBonusAfter;
                if (effAfter > 100f) effAfter = 100f;
                _landQiSum += effAfter - effBefore;
            }
            RefreshAverageQi();
        }

        private static void RefreshAverageQi()
        {
            _averageQi = _landIndices != null && _landIndices.Length > 0
                ? (float)(_landQiSum / _landIndices.Length) : 0f;
        }

        private static void RecountFlags()
        {
            _veinTiles = 0;
            _grassTiles = 0;
            _blessedTiles = 0;
            _oreTiles = 0;
            double sum = 0.0;
            if (_landIndices != null)
            {
                for (int k = 0; k < _landIndices.Length; k++)
                {
                    int i = _landIndices[k];
                    byte f = _flags[i];
                    if ((f & FlagVein) != 0) _veinTiles++;
                    if ((f & FlagGrass) != 0) _grassTiles++;
                    if ((f & FlagBlessed) != 0) _blessedTiles++;
                    if ((f & FlagOre) != 0) _oreTiles++;
                    sum += GetEffectiveAtIndex(i);
                }
            }
            _landQiSum = sum;
            RefreshAverageQi();
        }

        /// <summary>每年重掃洞天福地：連續高靈氣（≥ 門檻）且面積 ≥ 最小格數的連通區域。</summary>
        private static void RecomputeBlessed()
        {
            if (_flags == null || _landIndices == null || _landIndices.Length == 0)
            {
                _blessedTiles = 0;
                _blessedSiteCount = 0;
                return;
            }
            for (int k = 0; k < _landIndices.Length; k++)
            {
                _flags[_landIndices[k]] &= unchecked((byte)~FlagBlessed);
            }
            int w = _width;
            int h = _height;
            float threshold = XiuXianConfig.QiBlessedThreshold;
            int minTiles = XiuXianConfig.QiBlessedMinTiles;
            byte[] seen = new byte[_count];
            var stack = new Stack<int>();
            var comp = new List<int>();
            var candidates = new List<BlessedCandidate>();
            for (int k = 0; k < _landIndices.Length; k++)
            {
                int start = _landIndices[k];
                if (seen[start] != 0 || GetEffectiveAtIndex(start) < threshold)
                {
                    continue;
                }
                comp.Clear();
                stack.Clear();
                stack.Push(start);
                seen[start] = 1;
                float scoreSum = 0f;
                while (stack.Count > 0)
                {
                    int cur = stack.Pop();
                    comp.Add(cur);
                    scoreSum += GetEffectiveAtIndex(cur);
                    int x = cur % w;
                    int y = cur / w;
                    TryPushBlessed(cur - 1, x > 0, seen, stack);
                    TryPushBlessed(cur + 1, x + 1 < w, seen, stack);
                    TryPushBlessed(cur - w, y > 0, seen, stack);
                    TryPushBlessed(cur + w, y + 1 < h, seen, stack);
                }
                if (comp.Count >= minTiles)
                {
                    candidates.Add(new BlessedCandidate { Tiles = new List<int>(comp), Score = scoreSum / comp.Count });
                }
            }
            // 福地站點上限：避免靈脈＋靈草令 ≥95 的區域逐年增加，最後整條靈脈都變成洞天福地。
            // 先按平均有效靈氣高者優先（生成站點 cap=100 分數最高，會優先保留），同分取面積大者。
            candidates.Sort((a, b) =>
            {
                int c = b.Score.CompareTo(a.Score);
                return c != 0 ? c : b.Tiles.Count.CompareTo(a.Tiles.Count);
            });
            int maxSites = XiuXianConfig.QiBlessedSiteMax;
            int total = 0;
            int siteCount = 0;
            for (int c = 0; c < candidates.Count && siteCount < maxSites; c++)
            {
                List<int> tiles = candidates[c].Tiles;
                for (int j = 0; j < tiles.Count; j++)
                {
                    _flags[tiles[j]] |= FlagBlessed;
                }
                total += tiles.Count;
                siteCount++;
            }
            if (candidates.Count > maxSites)
            {
                ModClass.LogInfo("[QiMap] 洞天福地：高靈氣區塊=" + candidates.Count + "，只保留前 " + maxSites + " 處（QiBlessedSiteMax）");
            }
            _blessedTiles = total;
            _blessedSiteCount = siteCount;
        }

        private sealed class BlessedCandidate
        {
            public List<int> Tiles;
            public float Score;
        }

        private static void TryPushBlessed(int pIdx, bool pInBounds, byte[] pSeen, Stack<int> pStack)
        {
            if (!pInBounds || pIdx < 0 || pIdx >= _count)
            {
                return;
            }
            if (pSeen[pIdx] != 0 || _land[pIdx] == 0 || GetEffectiveAtIndex(pIdx) < XiuXianConfig.QiBlessedThreshold)
            {
                return;
            }
            pSeen[pIdx] = 1;
            pStack.Push(pIdx);
        }

        // ------------------------------------------------------------------
        // 查詢 / 消耗 / 死亡回歸 / 神力
        // ------------------------------------------------------------------

        private static float GetEffectiveAtIndex(int pIdx)
        {
            float v = _qi[pIdx];
            if ((_flags[pIdx] & FlagGrass) != 0)
            {
                v += XiuXianConfig.QiGrassBonus;
            }
            if (v < 0f) v = 0f;
            if (v > 100f) v = 100f;
            return v;
        }

        private static bool TryIndex(WorldTile pTile, out int pIdx)
        {
            pIdx = -1;
            if (!_initialized || pTile == null || _width <= 0 || _height <= 0)
            {
                return false;
            }
            if (pTile.x < 0 || pTile.x >= _width || pTile.y < 0 || pTile.y >= _height)
            {
                return false;
            }
            pIdx = pTile.y * _width + pTile.x;
            return pIdx >= 0 && pIdx < _count;
        }

        /// <summary>該格靈氣（含靈草永久加成，0–100）。未初始化回傳 P1b 常數 50。</summary>
        public static float GetEffectiveQi(WorldTile pTile)
        {
            int idx;
            if (!TryIndex(pTile, out idx))
            {
                return XiuXianConfig.QiDevValue;
            }
            return GetEffectiveAtIndex(idx);
        }

        public static float GetAmbientQi(WorldTile pTile)
        {
            int idx;
            if (!TryIndex(pTile, out idx))
            {
                return XiuXianConfig.QiDevValue;
            }
            return _qi[idx];
        }

        public static float GetCapQi(WorldTile pTile)
        {
            int idx;
            if (!TryIndex(pTile, out idx))
            {
                return XiuXianConfig.QiDevValue;
            }
            return _cap[idx];
        }

        public static bool IsVeinTile(WorldTile pTile)
        {
            int idx;
            return TryIndex(pTile, out idx) && (_flags[idx] & FlagVein) != 0;
        }

        public static bool HasGrass(WorldTile pTile)
        {
            int idx;
            return TryIndex(pTile, out idx) && (_flags[idx] & FlagGrass) != 0;
        }

        public static bool IsBlessed(WorldTile pTile)
        {
            int idx;
            return TryIndex(pTile, out idx) && (_flags[idx] & FlagBlessed) != 0;
        }

        public static bool HasOre(WorldTile pTile)
        {
            int idx;
            return TryIndex(pTile, out idx) && (_flags[idx] & FlagOre) != 0;
        }

        /// <summary>2-2 驗收用：靈脈格或上下左右相鄰 1 格。</summary>
        public static bool IsVeinNear(WorldTile pTile)
        {
            if (pTile == null) return false;
            if (IsVeinTile(pTile)) return true;
            try
            {
                MapBox world = _worldRef != null ? _worldRef : MapBox.instance;
                if (world == null || world.tiles_map == null) return false;
                int x = pTile.x;
                int y = pTile.y;
                if (x > 0 && IsVeinTile(world.tiles_map[x - 1, y])) return true;
                if (x + 1 < _width && IsVeinTile(world.tiles_map[x + 1, y])) return true;
                if (y > 0 && IsVeinTile(world.tiles_map[x, y - 1])) return true;
                if (y + 1 < _height && IsVeinTile(world.tiles_map[x, y + 1])) return true;
            }
            catch { }
            return false;
        }

        /// <summary>2-2 驗收用：是否為沙漠地形（與 TerrainBase 的沙漠判定一致）。</summary>
        public static bool IsDesertTile(WorldTile pTile)
        {
            if (pTile == null || pTile.main_type == null) return false;
            try
            {
                TileType mt = pTile.main_type;
                string id = (mt.id ?? "").ToLowerInvariant();
                string biome = "";
                try
                {
                    string biomeId = mt.biome_id ?? "";
                    biome = biomeId.ToLowerInvariant();
                    if (biome.Length == 0)
                    {
                        BiomeAsset ba = pTile.getBiome();
                        if (ba != null && ba.id != null) biome = ba.id.ToLowerInvariant();
                    }
                }
                catch { biome = ""; }
                return mt.sand || id.Contains("desert") || id.Contains("sand") || biome.Contains("desert");
            }
            catch
            {
                return false;
            }
        }

        /// <summary>修煉汲取：從該格目前靈氣扣除（不會扣靈草的永久加成，最低 0）。</summary>
        public static float ConsumeAt(WorldTile pTile, float pAmount)
        {
            int idx;
            if (pAmount <= 0f || !TryIndex(pTile, out idx))
            {
                return 0f;
            }
            float before = _qi[idx];
            float effBefore = GetEffectiveAtIndex(idx);
            float after = before - pAmount;
            if (after < 0f) after = 0f;
            _qi[idx] = after;
            float actual = before - after;
            _totalConsumed += actual;
            if (_land[idx] != 0)
            {
                _landQiSum += GetEffectiveAtIndex(idx) - effBefore;
                RefreshAverageQi();
            }
            return actual;
        }

        /// <summary>修士死亡：把一部分修為化為靈氣回歸所在格（靈氣循環，最多 QiDeathReturnMax）。</summary>
        public static void OnCultivatorDied(Actor pActor, CultivatorData pData)
        {
            try
            {
                if (!_initialized || pActor == null || pData == null || pData.cultivation <= 0.0)
                {
                    return;
                }
                WorldTile tile = null;
                try { tile = pActor.current_tile; } catch { tile = null; }
                int idx;
                if (!TryIndex(tile, out idx) || _land[idx] == 0)
                {
                    return;
                }
                float returned = (float)(pData.cultivation * 0.10);
                if (returned > XiuXianConfig.QiDeathReturnMax) returned = XiuXianConfig.QiDeathReturnMax;
                if (returned <= 0.01f) return;
                float before = _qi[idx];
                float effBefore = GetEffectiveAtIndex(idx);
                float after = before + returned;
                if (after > 100f) after = 100f;
                _qi[idx] = after;
                _totalReturned += (after - before);
                _landQiSum += GetEffectiveAtIndex(idx) - effBefore;
                RefreshAverageQi();
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[QiMap] OnCultivatorDied 例外：" + e.Message);
            }
        }

        /// <summary>靈脈灌注神力：以目標格為中心注入靈氣（半徑內遞減），達門檻的格自動標記為靈脈。</summary>
        public static bool InfuseArea(WorldTile pCenter, int pRadius, float pAmount)
        {
            try
            {
                MapBox world = MapBox.instance;
                if (world == null || pCenter == null || !EnsureInitialized(world))
                {
                    return false;
                }
                float beforeCenter = GetEffectiveQi(pCenter);
                int changed = 0;
                int newVein = 0;
                if (pRadius < 0) pRadius = 0;
                int r2 = pRadius * pRadius;
                for (int dy = -pRadius; dy <= pRadius; dy++)
                {
                    for (int dx = -pRadius; dx <= pRadius; dx++)
                    {
                        if (dx * dx + dy * dy > r2)
                        {
                            continue;
                        }
                        int x = pCenter.x + dx;
                        int y = pCenter.y + dy;
                        if (x < 0 || x >= _width || y < 0 || y >= _height)
                        {
                            continue;
                        }
                        int idx = y * _width + x;
                        if (_land[idx] == 0)
                        {
                            continue;
                        }
                        float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                        float falloff = pRadius > 0 ? 1f - 0.5f * (dist / pRadius) : 1f;
                        float add = pAmount * falloff;
                        float v = _qi[idx] + add;
                        if (v > 100f) v = 100f;
                        _qi[idx] = v;
                        bool isVein = (_flags[idx] & FlagVein) != 0;
                        if (!isVein && GetEffectiveAtIndex(idx) >= 80f)
                        {
                            _flags[idx] |= FlagVein;
                            isVein = true;
                            newVein++;
                        }
                        if (isVein && v > _cap[idx])
                        {
                            // 灌注出的靈脈要同時抬升恢復基底，否則高於 cap 的靈氣會慢慢回落，留下「假靈脈」標記。
                            _cap[idx] = v;
                        }
                        changed++;
                    }
                }
                RecountFlags();
                RecomputeBlessed();
                RecountFlags();
                bool infusedSaved = SaveNow(true, "infuse");
                if (!infusedSaved)
                {
                    ModClass.LogWarning("[QiMap] 靈脈灌注已套用，但寫入 custom_data 失敗（待遊戲存檔時可能不會保留）");
                }
                ModClass.LogInfo("[QiMap] 靈脈灌注：中心=(" + pCenter.x + "," + pCenter.y + ") 半徑=" + pRadius +
                    " 注入=" + pAmount.ToString("0.#") + " 受影響格=" + changed + " 新靈脈格=" + newVein +
                    " 中心靈氣 " + beforeCenter.ToString("0.0") + " → " + GetEffectiveQi(pCenter).ToString("0.0") +
                    "｜" + DebugSummary());
                return true;
            }
            catch (Exception e)
            {
                ModClass.LogError("[QiMap] InfuseArea 例外：" + e);
                return false;
            }
        }

        /// <summary>切換靈氣潮汐世界法則：開＝可恢復＋擴散（世界靈氣可增長）；關＝只耗不補（末法）。</summary>
        public static bool SetQiTide(bool pEnabled, string pReason)
        {
            try
            {
                bool before = _qiTide;
                MapBox world = _worldRef != null ? _worldRef : MapBox.instance;
                if (world == null)
                {
                    ModClass.LogWarning("[QiMap] 靈氣潮汐切換失敗：目前沒有世界");
                    return false;
                }
                bool staged = SaveSystem.WriteCustomString(world, Keys.SaveQiTide, pEnabled ? "1" : "0");
                if (!staged)
                {
                    ModClass.LogWarning("[QiMap] 靈氣潮汐切換失敗：更新 custom_data 失敗，維持" + (before ? "開" : "關"));
                    return false;
                }
                _qiTide = pEnabled;
                ModClass.LogInfo("[QiMap] 靈氣潮汐世界法則：" + (before ? "開" : "關") + " → " + (pEnabled ? "開" : "關") +
                    "（原因=" + pReason + "，已更新 custom_data，待遊戲存檔落盤）");
                return true;
            }
            catch (Exception e)
            {
                ModClass.LogError("[QiMap] SetQiTide 例外：" + e);
                return false;
            }
        }

        // ------------------------------------------------------------------
        // 存檔（量化 0–100 → byte；GZip＋Base64）
        // ------------------------------------------------------------------

        public static bool SaveNow(bool pForce, string pReason)
        {
            try
            {
                if (!_initialized || _worldRef == null)
                {
                    return false;
                }
                var sw = System.Diagnostics.Stopwatch.StartNew();
                int n = _count;
                byte[] payload = new byte[n * 3];
                for (int i = 0; i < n; i++)
                {
                    payload[i] = Quantize(_qi[i]);
                    payload[n + i] = Quantize(_cap[i]);
                    payload[2 * n + i] = _flags[i];
                }
                byte[] gz = Compress(payload);
                string encoded = SaveTag + "|" + _width + "|" + _height + "|" + Convert.ToBase64String(gz);
                bool ok = SaveSystem.WriteCustomString(_worldRef, Keys.SaveQiMap, encoded);
                bool tideOk = SaveSystem.WriteCustomString(_worldRef, Keys.SaveQiTide, _qiTide ? "1" : "0");
                sw.Stop();
                if (ok)
                {
                    _saveCount++;
                    _daysSinceSave = 0;
                    if (!tideOk)
                    {
                        ModClass.LogWarning("[QiMap] 潮汐法則寫回失敗（" + pReason + "）");
                    }
                    if (pForce || _saveCount <= 3)
                    {
                        ModClass.LogInfo("[QiMap] 已暫存至 custom_data（" + pReason + "；待遊戲存檔落盤）：" + _width + "x" + _height +
                            " 壓縮後=" + gz.Length + " bytes Base64=" + encoded.Length + " 字元 耗時=" +
                            sw.Elapsed.TotalMilliseconds.ToString("0.0") + "ms 第 " + _saveCount + " 次");
                    }
                }
                else if (pForce)
                {
                    ModClass.LogWarning("[QiMap] 寫入 custom_data 失敗（" + pReason + "）");
                }
                return ok;
            }
            catch (Exception e)
            {
                ModClass.LogError("[QiMap] SaveNow 例外（" + pReason + "）：" + e);
                return false;
            }
        }

        private static bool TryLoadMap(MapBox pWorld)
        {
            string raw = SaveSystem.ReadCustomString(pWorld, Keys.SaveQiMap);
            if (string.IsNullOrEmpty(raw))
            {
                return false; // 新世界／舊檔：正常，改用生成
            }
            try
            {
                string[] parts = raw.Split('|');
                if (parts.Length != 4 || parts[0] != SaveTag)
                {
                    ModClass.LogWarning("[QiMap] 存檔格式不符（長度=" + raw.Length + "），改為重新生成靈氣地圖");
                    return false;
                }
                int w;
                int h;
                if (!int.TryParse(parts[1], out w) || !int.TryParse(parts[2], out h) || w != _width || h != _height)
                {
                    ModClass.LogWarning("[QiMap] 存檔尺寸不符（存檔 " + parts[1] + "x" + parts[2] + "，目前 " + _width + "x" + _height + "），改為重新生成");
                    return false;
                }
                byte[] gz = Convert.FromBase64String(parts[3]);
                byte[] payload = Decompress(gz);
                int n = _count;
                if (payload == null || payload.Length != n * 3)
                {
                    ModClass.LogWarning("[QiMap] 存檔解壓長度不符（預期 " + (n * 3) + "，實際 " + (payload == null ? -1 : payload.Length) + "），改為重新生成");
                    return false;
                }
                for (int i = 0; i < n; i++)
                {
                    byte q = payload[i];
                    byte c = payload[n + i];
                    if (q > 100) q = 100;
                    if (c > 100) c = 100;
                    _qi[i] = q;
                    _cap[i] = c;
                    _flags[i] = (byte)(payload[2 * n + i] & 0x0F);
                    if (_land[i] == 0)
                    {
                        _qi[i] = 0f;
                        _cap[i] = 0f;
                        _flags[i] = 0;
                    }
                }
                ModClass.LogInfo("[QiMap] 已從存檔還原靈氣地圖（" + _width + "x" + _height + "，壓縮 " + gz.Length + " bytes）");
                return true;
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[QiMap] 讀取靈氣地圖失敗，改為重新生成：" + e.Message);
                return false;
            }
        }

        private static byte Quantize(float pValue)
        {
            if (float.IsNaN(pValue) || float.IsInfinity(pValue) || pValue <= 0f) return 0;
            if (pValue >= 100f) return 100;
            return (byte)Math.Round(pValue);
        }

        private static byte[] Compress(byte[] pData)
        {
            using (var ms = new MemoryStream())
            {
                using (var gz = new GZipStream(ms, CompressionMode.Compress, true))
                {
                    gz.Write(pData, 0, pData.Length);
                }
                return ms.ToArray();
            }
        }

        private static byte[] Decompress(byte[] pData)
        {
            using (var input = new MemoryStream(pData))
            using (var gz = new GZipStream(input, CompressionMode.Decompress))
            using (var output = new MemoryStream())
            {
                byte[] buf = new byte[8192];
                int read;
                while ((read = gz.Read(buf, 0, buf.Length)) > 0)
                {
                    output.Write(buf, 0, read);
                }
                return output.ToArray();
            }
        }

        // ------------------------------------------------------------------
        // 亂數（xorshift32；不影響 UnityEngine.Random 的遊戲序列）
        // ------------------------------------------------------------------

        private static uint NextUInt()
        {
            uint x = _rngState;
            if (x == 0u) x = 0x6D2B79F5u;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _rngState = x;
            return x;
        }

        private static float NextFloat()
        {
            return (NextUInt() & 0xFFFFFFu) / 16777216f;
        }

        public static string DebugSummary()
        {
            if (!_initialized)
            {
                return "未初始化";
            }
            return "靈氣平均=" + _averageQi.ToString("0.0") + "/100" +
                " 靈脈格=" + _veinTiles + " 靈草格=" + _grassTiles + " 福地站點=" + _blessedSiteCount + " 福地格=" + _blessedTiles +
                " 靈石礦=" + _oreTiles + " 潮汐=" + (_qiTide ? "開" : "關") +
                " 已汲取=" + _totalConsumed.ToString("0.0") + " 死亡回歸=" + _totalReturned.ToString("0.0") +
                " 存檔寫回=" + _saveCount + " 讀取=" + _loadCount + " 生成=" + _generateCount;
        }

        public static string DescribeTile(WorldTile pTile)
        {
            int idx;
            if (!TryIndex(pTile, out idx))
            {
                return "無資料";
            }
            var tags = new List<string>();
            if ((_flags[idx] & FlagVein) != 0) tags.Add("靈脈");
            if ((_flags[idx] & FlagGrass) != 0) tags.Add("靈草");
            if ((_flags[idx] & FlagBlessed) != 0) tags.Add("洞天福地");
            if ((_flags[idx] & FlagOre) != 0) tags.Add("靈石礦");
            string tagText = tags.Count > 0 ? "（" + string.Join("、", tags.ToArray()) + "）" : "";
            return GetEffectiveAtIndex(idx).ToString("0.0") + "/100" + tagText;
        }
    }
}
