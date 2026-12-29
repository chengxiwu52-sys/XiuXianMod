using System;
using System.Collections.Generic;
using System.Text;
using NeoModLoader.General;
using UnityEngine;
using UnityEngine.UI;
using XiuXianMod.Core;
using XiuXianMod.Data;
using XiuXianMod.Items;
using XiuXianMod.Systems;

namespace XiuXianMod.Content.UI
{
    /// <summary>
    /// 修士面板（P1a 第一版）：自建一個 ScreenSpaceOverlay Canvas + 背景 + 單一 Text，
    /// 逐行顯示 姓名／靈根／境界／修為／修煉速度倍率／所在格靈氣／壽元／世界識別＋側表筆數。
    /// 不使用 NML 的 WindowCreator.CreateEmptyWindow：它載入的 "windows/empty" 是帶「未找到」佔位圖的模板，
    /// 直接在原版 ScrollWindow 裡開會先被 HoveringBgIconManager 空委派炸掉、也看不到自訂文字。
    /// 點一下面板任意處即可關閉；同時把同樣的內容印到 Player.log（[修士面板]），沒開面板也能在 log 驗收。
    /// P2：所在格靈氣改讀 QiMapSystem（含靈脈／靈草永久加成／洞天福地／靈石礦標記），修煉速度顯示靈根×靈氣×福地×同格共享合計倍率；並顯示靈氣潮汐世界法則開關狀態。
    /// </summary>
    public static class CultivatorPanel
    {
        private static GameObject _canvasGo;
        private static GameObject _panelGo;
        private static Text _titleText;
        private static Text _text;

        public static void Show(Actor pActor)
        {
            try
            {
                if (pActor == null || pActor.data == null)
                {
                    return;
                }
                string info = BuildInfo(pActor);
                ModClass.LogInfo("[修士面板] " + info.Replace("\r", "").Replace("\n", " ｜ "));

                EnsureUi();
                if (_text == null || _titleText == null || _panelGo == null)
                {
                    ModClass.LogError("[修士面板] UI 尚未建立成功，無法顯示面板");
                    return;
                }
                _titleText.text = "【" + LM.Get(Keys.WindowCultivatorTitle) + "】";
                _text.text = info + "\n" + LM.Get(Keys.PanelCloseHint);
                _panelGo.SetActive(true);
                _panelGo.transform.SetAsLastSibling();
                ModClass.LogInfo("[修士面板] 面板已顯示（自建 Canvas）");
            }
            catch (Exception e)
            {
                ModClass.LogError("[修士面板] Show 例外：" + e);
            }
        }

        /// <summary>關閉修士面板（世界被清空／切換時呼叫，避免舊世界資料留在畫面上）。</summary>
        public static void Hide(string pReason)
        {
            try
            {
                if (_panelGo != null && _panelGo.activeSelf)
                {
                    _panelGo.SetActive(false);
                    ModClass.LogInfo("[修士面板] 已關閉（" + pReason + "）");
                }
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[修士面板] Hide 例外：" + e.Message);
            }
        }

        private static string BuildInfo(Actor pActor)
        {
            var sb = new StringBuilder();
            CultivatorData data = SideTableSystem.Find(pActor);

            // 姓名
            sb.AppendLine(Label(Keys.PanelName) + pActor.getName() + "（#" + pActor.data.id + "）");

            // 靈根
            string rootText;
            float speed = 0f;
            RootDef rootDef = data == null ? null : RootTable.Get(data.rootId);
            if (rootDef == null)
            {
                rootText = LM.Get(Keys.PanelRootNone);
            }
            else
            {
                speed = rootDef.SpeedMultiplier;
                rootText = LM.Get(Keys.TraitLocale(rootDef.Id));
                string elements = DescribeElements(data.elementMask);
                if (!string.IsNullOrEmpty(elements))
                {
                    rootText += "（" + elements + "）";
                }
            }
            sb.AppendLine(Label(Keys.PanelRoot) + rootText);

            // 境界
            RealmDef realm = data == null ? RealmTable.Get(RealmTable.MortalIndex) : RealmTable.GetById(data.realmId);
            if (realm == null)
            {
                realm = RealmTable.Get(RealmTable.MortalIndex);
            }
            sb.AppendLine(Label(Keys.PanelRealm) + LM.Get(realm.NameLocaleKey));

            // 修為
            double cult = data == null ? 0.0 : data.cultivation;
            string cultText;
            if (realm.Index == RealmTable.MaxIndex && cult >= realm.RequiredCultivation)
            {
                cultText = (realm.RequiredCultivation).ToString("0") + " / " + realm.RequiredCultivation.ToString("0") +
                    "・" + LM.Get(Keys.PanelCultivationMax);
            }
            else
            {
                cultText = cult.ToString("0.0") + " / " + realm.RequiredCultivation.ToString("0");
            }
            sb.AppendLine(Label(Keys.PanelCultivation) + cultText);

            // 確保靈氣地圖已就緒（新世界／讀檔後第一次開面板）
            try { QiMapSystem.EnsureInitialized(MapBox.instance); } catch { }
            bool qiReady = QiMapSystem.Ready;

            // 修煉速度倍率（P2：靈根 × 所在格靈氣倍率 × 洞天福地加成 × 同格共享 1/crowd；crowd 即時統計）
            float qi = qiReady ? QiMapSystem.GetEffectiveQi(pActor.current_tile) : XiuXianConfig.QiDevValue;
            bool vein = qiReady && QiMapSystem.IsVeinTile(pActor.current_tile);
            bool grass = qiReady && QiMapSystem.HasGrass(pActor.current_tile);
            bool blessed = qiReady && QiMapSystem.IsBlessed(pActor.current_tile);
            bool ore = qiReady && QiMapSystem.HasOre(pActor.current_tile);
            double qiFactor = qi / 50.0;
            double blessedMult = blessed ? XiuXianConfig.QiBlessedMeditationMultiplier : 1.0;
            int crowd = CultivationSystem.GetCrowdCount(pActor.current_tile);
            double crowdShare = crowd > 1 ? 1.0 / crowd : 1.0;
            double qiDevMult = (data != null && data.qiDeviationDays > 0) ? XiuXianConfig.QiDeviationCultivationMultiplier : 1.0;
            double artifactMult = ArtifactSystem.GetCultivationMultiplier(data);
            try { SectSystem.EnsureFreshForPanel(); } catch { }
            double sectMult = data == null ? 1.0 : SectSystem.GetCultivationMultiplier(pActor, data);
            double totalSpeed = speed * qiFactor * blessedMult * crowdShare * qiDevMult * artifactMult * sectMult;
            string speedText = "×" + totalSpeed.ToString("0.00") + "（" + LM.Get(Keys.PanelRoot) + " ×" + speed.ToString("0.0") +
                "・" + LM.Get(Keys.PanelQi) + " ×" + qiFactor.ToString("0.00") +
                (blessed ? "・" + LM.Get(Keys.PanelQiBlessed) + " ×" + blessedMult.ToString("0.00") : "") +
                (crowd > 1 ? "・" + LM.Get(Keys.PanelCrowd) + " ÷" + crowd : "") +
                (qiDevMult < 1.0 ? "・" + LM.Get(Keys.PanelQiDeviation) + " ×" + qiDevMult.ToString("0.00") : "") +
                (artifactMult > 1.0 ? "・" + LM.Get(Keys.PanelArtifacts) + " ×" + artifactMult.ToString("0.00") : "") +
                (sectMult > 1.0 ? "・" + LM.Get(Keys.PanelSect) + " ×" + sectMult.ToString("0.00") : "") + "）";
            sb.AppendLine(Label(Keys.PanelSpeed) + speedText);

            // 所在格靈氣（P2 改讀每格靈氣；顯示靈脈／靈草／洞天福地／靈石礦標記）
            var qiTags = new List<string>();
            if (vein) qiTags.Add(LM.Get(Keys.PanelQiVein));
            if (grass) qiTags.Add(LM.Get(Keys.PanelQiGrass));
            if (blessed) qiTags.Add(LM.Get(Keys.PanelQiBlessed));
            if (ore) qiTags.Add(LM.Get(Keys.PanelQiOre));
            string qiText = qi.ToString("0.0") + " / 100";
            if (qiTags.Count > 0)
            {
                qiText += "（" + string.Join("・", qiTags.ToArray()) + "）";
            }
            else
            {
                qiText += "（" + LM.Get(Keys.PanelQiNone) + "）";
            }
            sb.AppendLine(Label(Keys.PanelQi) + qiText);
            sb.AppendLine(Label(Keys.PanelQiTide) + LM.Get(QiMapSystem.QiTideEnabled ? Keys.PanelQiTideOn : Keys.PanelQiTideOff));

            // 壽元
            string lifespanText = "?";
            try
            {
                if (pActor.stats != null)
                {
                    lifespanText = pActor.stats["lifespan"].ToString("0");
                }
            }
            catch { }
            sb.AppendLine(Label(Keys.PanelLifespan) + lifespanText);

            // P3：丹藥／法器／走火入魔／飛升
            string pillsText = data == null ? LM.Get(Keys.PanelNone)
                : data.pillsTaken + "（" + LM.Get(Keys.PanelPills) + " +" + (data.breakthroughBonus * 100.0).ToString("0") + "%）";
            sb.AppendLine(Label(Keys.PanelPills) + pillsText);
            string artifactsText = LM.Get(Keys.PanelNone);
            if (data != null && data.artifactMask != 0)
            {
                List<string> owned = ArtifactSystem.GetOwnedLocaleKeys(data.artifactMask);
                var names = new List<string>();
                for (int i = 0; i < owned.Count; i++)
                {
                    string n = LM.Get(owned[i]);
                    names.Add(string.IsNullOrEmpty(n) ? owned[i] : n);
                }
                artifactsText = string.Join("、", names.ToArray());
            }
            sb.AppendLine(Label(Keys.PanelArtifacts) + artifactsText);
            string devText = (data != null && data.qiDeviationDays > 0)
                ? LM.Get(Keys.PanelQiDeviationActive) + data.qiDeviationDays + LM.Get(Keys.PanelDayUnit)
                : LM.Get(Keys.PanelQiDeviationNone);
            sb.AppendLine(Label(Keys.PanelQiDeviation) + devText);
            sb.AppendLine(Label(Keys.PanelAscended) +
                LM.Get(data != null && data.ascended ? Keys.PanelAscendedYes : Keys.PanelAscendedNo));

            // P4：宗門頭銜／流派／師傅／仙緣
            int sectTitle = SectSystem.TitleNone;
            int sectPath = SectSystem.PathNone;
            bool inSect = SectSystem.TryGetTitle(pActor, out sectTitle, out sectPath);
            string sectTitleText = inSect ? LM.Get(SectSystem.GetTitleLocaleKey(sectTitle)) : LM.Get(Keys.SectTitleNone);
            sb.AppendLine(Label(Keys.PanelSect) + sectTitleText);
            string pathText = inSect ? LM.Get(SectSystem.GetPathLocaleKey(sectPath)) : LM.Get(Keys.SectPathNone);
            sb.AppendLine(Label(Keys.PanelSectPath) + pathText);
            string masterName = SectSystem.GetMasterName(data);
            sb.AppendLine(Label(Keys.PanelSectMaster) + (string.IsNullOrEmpty(masterName) ? LM.Get(Keys.PanelNone) : masterName));
            sb.AppendLine(Label(Keys.PanelDestiny) + LM.Get(data != null && data.guaranteedBreakthrough ? Keys.PanelDestinyReady : Keys.PanelDestinyNone));

            // 世界識別＋側表筆數
            string uid = SideTableSystem.WorldUid ?? "";
            string uidShort = uid.Length > 8 ? uid.Substring(0, 8) + "…" : uid;
            sb.AppendLine(Label(Keys.PanelWorld) + uidShort);
            sb.AppendLine(Label(Keys.PanelSideTable) + SideTableSystem.Count);

            if (data == null)
            {
                sb.AppendLine(LM.Get(Keys.PanelNoData));
            }
            return sb.ToString();
        }

        private static string Label(string pKey)
        {
            return LM.Get(pKey) + "：";
        }

        private static string DescribeElements(int pMask)
        {
            try
            {
                var keys = RootTable.ElementLocaleKeys(pMask);
                var sb = new StringBuilder();
                for (int i = 0; i < keys.Count; i++)
                {
                    sb.Append(LM.Get(keys[i]));
                }
                return sb.ToString();
            }
            catch
            {
                return "";
            }
        }

        private static Font ResolveFont()
        {
            try
            {
                // 借用場景中任一已載入的 UI Text 字型（跟遊戲 UI 同一套，支援簡繁中文）
                Text[] all = Resources.FindObjectsOfTypeAll<Text>();
                if (all != null)
                {
                    for (int i = 0; i < all.Length; i++)
                    {
                        if (all[i] != null && all[i].font != null)
                        {
                            return all[i].font;
                        }
                    }
                }
            }
            catch { }
            try
            {
                Font os = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Arial" }, 24);
                if (os != null)
                {
                    return os;
                }
            }
            catch { }
            try
            {
                return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            catch { }
            return null;
        }

        private static Image CreateSlicedImage(Transform pParent, string pGoName, string pKey,
            Vector2 pAnchorMin, Vector2 pAnchorMax, Vector2 pOffsetMin, Vector2 pOffsetMax, string pPanelLabel)
        {
            Sprite sp = ArtAssets.Get(pKey, null);
            if (sp == null)
            {
                ModClass.LogWarning(ArtAssets.LogTag + "[" + pPanelLabel + "] " + pKey + " 載入失敗，略過裝飾");
                return null;
            }
            GameObject go = new GameObject(pGoName);
            go.transform.SetParent(pParent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = pAnchorMin;
            rt.anchorMax = pAnchorMax;
            rt.offsetMin = pOffsetMin;
            rt.offsetMax = pOffsetMax;
            Image img = go.AddComponent<Image>();
            img.sprite = sp;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            img.pixelsPerUnitMultiplier = ArtAssets.UiSliceMultiplier(sp);
            img.raycastTarget = false;
            ModClass.LogInfo(ArtAssets.LogTag + "[" + pPanelLabel + "] 已套 9-slice：" + pKey +
                " border=" + sp.border.ToString() + " ppu=" + sp.pixelsPerUnit.ToString("0.##") +
                " multiplier=" + img.pixelsPerUnitMultiplier.ToString("0.##"));
            return img;
        }

        private static void EnsureUi()
        {
            if (_canvasGo != null && _panelGo != null && _text != null && _titleText != null)
            {
                return;
            }
            try
            {
                Font font = ResolveFont();
                if (font == null)
                {
                    ModClass.LogWarning("[修士面板] 取不到任何可用字型，面板文字可能不顯示");
                }

                // Canvas（ScreenSpaceOverlay，置頂）
                _canvasGo = new GameObject("XiuXianPanelCanvas");
                UnityEngine.Object.DontDestroyOnLoad(_canvasGo);
                Canvas canvas = _canvasGo.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 9000;
                _canvasGo.AddComponent<GraphicRaycaster>();

                // 面板（760×520）：美術專項 M4 套 9-slice 木框＋標題匾＋底部金飾線；取不到時退回深棕純色＋金邊
                _panelGo = new GameObject("XiuXianPanel");
                _panelGo.transform.SetParent(_canvasGo.transform, false);
                RectTransform prt = _panelGo.AddComponent<RectTransform>();
                prt.anchorMin = new Vector2(0.5f, 0.5f);
                prt.anchorMax = new Vector2(0.5f, 0.5f);
                prt.pivot = new Vector2(0.5f, 0.5f);
                prt.sizeDelta = new Vector2(760f, 520f);
                prt.anchoredPosition = new Vector2(0f, 0f);

                Image bg = _panelGo.AddComponent<Image>();
                bg.raycastTarget = true;
                Sprite frame = ArtAssets.Get(XiuXianConfig.PanelFrameKey, null);
                bool hasFrame = frame != null;
                if (hasFrame)
                {
                    bg.sprite = frame;
                    bg.type = Image.Type.Sliced;
                    bg.color = Color.white;
                    bg.pixelsPerUnitMultiplier = ArtAssets.UiSliceMultiplier(frame);
                    ModClass.LogInfo(ArtAssets.LogTag + "[修士面板] 背景已套 9-slice：" + XiuXianConfig.PanelFrameKey +
                        " border=" + frame.border.ToString() + " ppu=" + frame.pixelsPerUnit.ToString("0.##") +
                        " multiplier=" + bg.pixelsPerUnitMultiplier.ToString("0.##"));
                }
                else
                {
                    bg.color = new Color(0.23f, 0.20f, 0.15f, 0.96f);
                    Outline outline = _panelGo.AddComponent<Outline>();
                    outline.effectColor = new Color(0.82f, 0.68f, 0.36f, 1f);
                    outline.effectDistance = new Vector2(3f, -3f);
                    ModClass.LogWarning(ArtAssets.LogTag + "[修士面板] 9-slice 外框載入失敗，沿用純色背景");
                }

                Button closeBtn = _panelGo.AddComponent<Button>();
                closeBtn.targetGraphic = bg;
                closeBtn.transition = Selectable.Transition.None;
                closeBtn.onClick.AddListener(() =>
                {
                    try
                    {
                        if (_panelGo != null)
                        {
                            _panelGo.SetActive(false);
                            ModClass.LogInfo("[修士面板] 已關閉");
                        }
                    }
                    catch { }
                });

                // 標題匾（上，30..86）與底部金飾線（下，30..38）：M4 新接；raycastTarget=false 不影響點面板關閉
                float headerInset = 30f;
                float headerTop = 30f;
                float headerH = 56f;
                if (hasFrame)
                {
                    CreateSlicedImage(_panelGo.transform, "XiuXianPanelHeader", XiuXianConfig.PanelHeaderKey,
                        new Vector2(0f, 1f), new Vector2(1f, 1f),
                        new Vector2(headerInset, -(headerTop + headerH)), new Vector2(-headerInset, -headerTop),
                        "修士面板");
                    CreateSlicedImage(_panelGo.transform, "XiuXianPanelDivider", XiuXianConfig.PanelDividerKey,
                        new Vector2(0f, 0f), new Vector2(1f, 0f),
                        new Vector2(70f, 30f), new Vector2(-70f, 38f),
                        "修士面板");
                }

                // 標題文字（壓在標題匾上，置中）
                float titleTop = hasFrame ? headerTop : 16f;
                float titleH = hasFrame ? headerH : 38f;
                float titleInset = hasFrame ? headerInset + 18f : 34f;
                GameObject titleGo = new GameObject("XiuXianPanelTitle");
                titleGo.transform.SetParent(_panelGo.transform, false);
                RectTransform trt = titleGo.AddComponent<RectTransform>();
                trt.anchorMin = new Vector2(0f, 1f);
                trt.anchorMax = new Vector2(1f, 1f);
                trt.offsetMin = new Vector2(titleInset, -(titleTop + titleH));
                trt.offsetMax = new Vector2(-titleInset, -titleTop);
                Text title = titleGo.AddComponent<Text>();
                title.font = font;
                title.fontSize = hasFrame ? 20 : 22;
                title.lineSpacing = 1f;
                title.alignment = TextAnchor.MiddleCenter;
                title.horizontalOverflow = HorizontalWrapMode.Overflow;
                title.verticalOverflow = VerticalWrapMode.Overflow;
                title.supportRichText = false;
                title.color = new Color(1f, 0.88f, 0.55f, 1f);
                title.raycastTarget = false;
                _titleText = title;

                // 內文文字（M4 調整字級／行距與內距，確保 20 行內容全在框內；文字內容不變）
                GameObject textGo = new GameObject("XiuXianPanelText");
                textGo.transform.SetParent(_panelGo.transform, false);
                RectTransform bodyRt = textGo.AddComponent<RectTransform>();
                bodyRt.anchorMin = new Vector2(0f, 0f);
                bodyRt.anchorMax = new Vector2(1f, 1f);
                bodyRt.offsetMin = new Vector2(46f, hasFrame ? 48f : 28f);
                bodyRt.offsetMax = new Vector2(-46f, -(hasFrame ? 90f : 62f));

                Text text = textGo.AddComponent<Text>();
                text.font = font;
                text.fontSize = 15;
                text.lineSpacing = 0.86f;
                text.alignment = TextAnchor.UpperLeft;
                text.horizontalOverflow = HorizontalWrapMode.Wrap;
                text.verticalOverflow = VerticalWrapMode.Overflow;
                text.supportRichText = true;
                text.color = new Color(1f, 0.94f, 0.78f, 1f);
                text.raycastTarget = false;

                _text = text;
                _panelGo.SetActive(false);
                ModClass.LogInfo("[修士面板] UI 已建立（Canvas + 自繪面板，font=" + (font == null ? "null" : font.name) +
                    " frame=" + (hasFrame ? "9-slice" : "fallback") + "）");
            }
            catch (Exception e)
            {
                ModClass.LogError("[修士面板] EnsureUi 例外：" + e);
            }
        }
    }
}
