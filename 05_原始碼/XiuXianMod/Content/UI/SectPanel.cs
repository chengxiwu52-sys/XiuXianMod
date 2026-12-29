using System;
using System.Collections.Generic;
using System.Text;
using NeoModLoader.General;
using UnityEngine;
using UnityEngine.UI;
using XiuXianMod.Core;
using XiuXianMod.Data;
using XiuXianMod.Systems;

namespace XiuXianMod.Content.UI
{
    /// <summary>
    /// P4 宗門面板：自建 Canvas（與修士面板同款暖棕金邊風格，點一下關閉）。
    /// 可指定王國顯示單一宗門詳情，或顯示全部宗門概覽；同時把內容印到 Player.log（[宗門面板]）。
    /// </summary>
    public static class SectPanel
    {
        private static GameObject _canvasGo;
        private static GameObject _panelGo;
        private static Text _titleText;
        private static Text _text;
        private const int MaxListedSects = 6;

        public static void Show(Kingdom pFocus)
        {
            try
            {
                MapBox world = MapBox.instance;
                if (world == null || world.map_stats == null)
                {
                    ModClass.LogInfo("[宗門面板] 世界尚未就緒，略過");
                    return;
                }
                SectSystem.EnsureFreshForPanel();
                string info = pFocus != null ? BuildKingdomInfo(pFocus) : BuildOverview(world);
                ModClass.LogInfo("[宗門面板] " + info.Replace("\r", "").Replace("\n", " ｜ "));

                EnsureUi();
                if (_text == null || _titleText == null || _panelGo == null)
                {
                    ModClass.LogError("[宗門面板] UI 尚未建立成功，無法顯示面板");
                    return;
                }
                _titleText.text = "【" + LM.Get(Keys.WindowSectTitle) + "】";
                _text.text = info + "\n" + LM.Get(Keys.PanelCloseHint);
                _panelGo.SetActive(true);
                _panelGo.transform.SetAsLastSibling();
                ModClass.LogInfo("[宗門面板] 面板已顯示（自建 Canvas）");
            }
            catch (Exception e)
            {
                ModClass.LogError("[宗門面板] Show 例外：" + e);
            }
        }

        public static void Hide(string pReason)
        {
            try
            {
                if (_panelGo != null && _panelGo.activeSelf)
                {
                    _panelGo.SetActive(false);
                    ModClass.LogInfo("[宗門面板] 已關閉（" + pReason + "）");
                }
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[宗門面板] Hide 例外：" + e.Message);
            }
        }

        private static string BuildOverview(MapBox pWorld)
        {
            var sb = new StringBuilder();
            List<Kingdom> sects = SectSystem.GetSectKingdoms(pWorld);
            sb.AppendLine(LM.Get(Keys.SectPanelSummary) + ": " + sects.Count + " / " + SectSystem.LocalizedSummary());
            if (sects.Count == 0)
            {
                sb.AppendLine(LM.Get(Keys.SectPanelNoSect));
                return sb.ToString();
            }
            int limit = Math.Min(sects.Count, MaxListedSects);
            for (int i = 0; i < limit; i++)
            {
                if (i > 0) sb.AppendLine("────────────");
                AppendKingdom(sb, pWorld, sects[i], false);
            }
            if (sects.Count > limit)
            {
                sb.AppendLine(LM.Get(Keys.SectPanelTooMany) + " (+" + (sects.Count - limit) + ")");
            }
            return sb.ToString();
        }

        private static string BuildKingdomInfo(Kingdom pKingdom)
        {
            var sb = new StringBuilder();
            if (pKingdom == null || !SectSystem.HasSect(pKingdom))
            {
                sb.AppendLine(LM.Get(Keys.SectPanelNoSect));
                return sb.ToString();
            }
            AppendKingdom(sb, MapBox.instance, pKingdom, true);
            return sb.ToString();
        }

        private static void AppendKingdom(StringBuilder sb, MapBox pWorld, Kingdom pKingdom, bool pDetail)
        {
            string kname = SectSystem.GetKingdomName(pKingdom);
            long leaderId = SectSystem.GetLeaderActorId(pKingdom);
            int path = SectSystem.GetPath(pKingdom);
            int elders = SectSystem.GetLastElders(pKingdom);
            int inner = SectSystem.GetLastInner(pKingdom);
            int outer = SectSystem.GetLastOuter(pKingdom);
            int pop = SectSystem.GetLastPop(pKingdom);
            int cult = SectSystem.GetLastCultivators(pKingdom);
            int jin = SectSystem.GetLastJin(pKingdom);
            bool declining = SectSystem.IsDeclining(pKingdom);
            int wars = SectSystem.GetWarsFought(pKingdom);
            int activeWars = SectSystem.GetActiveWars(pKingdom);

            sb.AppendLine(Line(Keys.SectPanelKingdom, kname));
            string leaderName = LM.Get(Keys.SectPanelNone);
            string leaderRealm = "";
            if (leaderId > 0)
            {
                Actor leader = FindActor(pWorld, leaderId);
                if (leader != null)
                {
                    leaderName = leader.getName() + "（#" + leaderId + "）";
                    CultivatorData ld = SideTableSystem.FindCached(leaderId);
                    if (ld != null && ld.realmRef != null)
                    {
                        string rn = LM.Get(ld.realmRef.NameLocaleKey);
                        leaderRealm = string.IsNullOrEmpty(rn) ? ld.realmRef.Id : rn;
                    }
                }
                else
                {
                    leaderName = "#" + leaderId;
                }
            }
            sb.AppendLine(Line(Keys.SectPanelLeader, leaderName + (string.IsNullOrEmpty(leaderRealm) ? "" : " / " + leaderRealm)));
            sb.AppendLine(Line(Keys.SectPanelPath, LM.Get(SectSystem.GetPathLocaleKey(path))));
            sb.AppendLine(Line(Keys.SectPanelElders, elders.ToString()));
            sb.AppendLine(Line(Keys.SectPanelInner, inner.ToString()));
            sb.AppendLine(Line(Keys.SectPanelOuter, outer + " (" + LM.Get(Keys.SectPanelKingdom) + " " + pop +
                " / " + LM.Get(Keys.PanelRealm) + " " + LM.Get(Keys.SectPanelAboveQi) + " " + cult +
                " / " + LM.Get(Keys.SectPanelAboveJin) + " " + jin + ")"));
            sb.AppendLine(Line(Keys.SectPanelFounded, SectSystem.GetFoundedYear(pKingdom) + LM.Get(Keys.SectPanelYearUnit)));
            sb.AppendLine(Line(Keys.SectPanelStatus,
                LM.Get(declining ? Keys.SectPanelDeclining : Keys.SectPanelActive) +
                (declining ? " (" + LM.Get(Keys.SectPanelVacantPrefix) + " " + SectSystem.GetVacantDays(pKingdom) + " " +
                    LM.Get(Keys.PanelDayUnit) + ")" : "")));
            sb.AppendLine(Line(Keys.SectPanelWars, wars + " (" + LM.Get(Keys.SectPanelActive) + " " + activeWars + ")"));
            if (pDetail)
            {
                int veins = SectSystem.CountVeinTiles(pWorld, pKingdom);
                sb.AppendLine(Line(Keys.SectPanelVeins, veins.ToString()));
                sb.AppendLine(LM.Get(Keys.PanelSect) + ": " + SectSystem.LocalizedSummary());
            }
        }

        private static string Line(string pKey, string pValue)
        {
            string label = LM.Get(pKey);
            return (string.IsNullOrEmpty(label) ? pKey : label) + ": " + (pValue ?? "");
        }

        private static Actor FindActor(MapBox pWorld, long pActorId)
        {
            try
            {
                var list = pWorld != null && pWorld.units != null ? pWorld.units.units_only_alive : null;
                if (list == null) return null;
                for (int i = 0; i < list.Count; i++)
                {
                    Actor a = list[i];
                    if (a != null && a.data != null && a.data.id == pActorId) return a;
                }
            }
            catch { }
            return null;
        }

        private static Font ResolveFont()
        {
            try
            {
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
                _canvasGo = new GameObject("XiuXianSectPanelCanvas");
                UnityEngine.Object.DontDestroyOnLoad(_canvasGo);
                Canvas canvas = _canvasGo.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 9001;
                _canvasGo.AddComponent<GraphicRaycaster>();

                // 面板（860×640）：美術專項 M4 套 9-slice 木框＋標題匾＋底部金飾線；取不到時退回深棕純色＋金邊
                _panelGo = new GameObject("XiuXianSectPanel");
                _panelGo.transform.SetParent(_canvasGo.transform, false);
                RectTransform prt = _panelGo.AddComponent<RectTransform>();
                prt.anchorMin = new Vector2(0.5f, 0.5f);
                prt.anchorMax = new Vector2(0.5f, 0.5f);
                prt.pivot = new Vector2(0.5f, 0.5f);
                prt.sizeDelta = new Vector2(860f, 640f);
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
                    ModClass.LogInfo(ArtAssets.LogTag + "[宗門面板] 背景已套 9-slice：" + XiuXianConfig.PanelFrameKey +
                        " border=" + frame.border.ToString() + " ppu=" + frame.pixelsPerUnit.ToString("0.##") +
                        " multiplier=" + bg.pixelsPerUnitMultiplier.ToString("0.##"));
                }
                else
                {
                    bg.color = new Color(0.23f, 0.20f, 0.15f, 0.96f);
                    Outline outline = _panelGo.AddComponent<Outline>();
                    outline.effectColor = new Color(0.82f, 0.68f, 0.36f, 1f);
                    outline.effectDistance = new Vector2(3f, -3f);
                    ModClass.LogWarning(ArtAssets.LogTag + "[宗門面板] 9-slice 外框載入失敗，沿用純色背景");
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
                            ModClass.LogInfo("[宗門面板] 已關閉");
                        }
                    }
                    catch { }
                });

                // 標題匾（上，30..86）與底部金飾線（下，30..38）：M4 新接；raycastTarget=false 不影響點面板關閉
                float headerInset = 32f;
                float headerTop = 30f;
                float headerH = 56f;
                if (hasFrame)
                {
                    CreateSlicedImage(_panelGo.transform, "XiuXianSectPanelHeader", XiuXianConfig.PanelHeaderKey,
                        new Vector2(0f, 1f), new Vector2(1f, 1f),
                        new Vector2(headerInset, -(headerTop + headerH)), new Vector2(-headerInset, -headerTop),
                        "宗門面板");
                    CreateSlicedImage(_panelGo.transform, "XiuXianSectPanelDivider", XiuXianConfig.PanelDividerKey,
                        new Vector2(0f, 0f), new Vector2(1f, 0f),
                        new Vector2(80f, 30f), new Vector2(-80f, 38f),
                        "宗門面板");
                }

                // 標題文字（壓在標題匾上，置中）
                float titleTop = hasFrame ? headerTop : 16f;
                float titleH = hasFrame ? headerH : 38f;
                float titleInset = hasFrame ? headerInset + 22f : 34f;
                GameObject titleGo = new GameObject("XiuXianSectPanelTitle");
                titleGo.transform.SetParent(_panelGo.transform, false);
                RectTransform trt = titleGo.AddComponent<RectTransform>();
                trt.anchorMin = new Vector2(0f, 1f);
                trt.anchorMax = new Vector2(1f, 1f);
                trt.offsetMin = new Vector2(titleInset, -(titleTop + titleH));
                trt.offsetMax = new Vector2(-titleInset, -titleTop);
                Text title = titleGo.AddComponent<Text>();
                title.font = font;
                title.fontSize = hasFrame ? 21 : 22;
                title.lineSpacing = 1f;
                title.alignment = TextAnchor.MiddleCenter;
                title.horizontalOverflow = HorizontalWrapMode.Overflow;
                title.verticalOverflow = VerticalWrapMode.Overflow;
                title.supportRichText = false;
                title.color = new Color(1f, 0.88f, 0.55f, 1f);
                title.raycastTarget = false;
                _titleText = title;

                // 內文文字（M4 調整字級／行距與內距；文字內容不變）
                GameObject textGo = new GameObject("XiuXianSectPanelText");
                textGo.transform.SetParent(_panelGo.transform, false);
                RectTransform bodyRt = textGo.AddComponent<RectTransform>();
                bodyRt.anchorMin = new Vector2(0f, 0f);
                bodyRt.anchorMax = new Vector2(1f, 1f);
                bodyRt.offsetMin = new Vector2(48f, hasFrame ? 48f : 24f);
                bodyRt.offsetMax = new Vector2(-48f, -(hasFrame ? 92f : 62f));

                Text text = textGo.AddComponent<Text>();
                text.font = font;
                text.fontSize = 17;
                text.lineSpacing = 0.95f;
                text.alignment = TextAnchor.UpperLeft;
                text.horizontalOverflow = HorizontalWrapMode.Wrap;
                text.verticalOverflow = VerticalWrapMode.Overflow;
                text.supportRichText = true;
                text.color = new Color(1f, 0.94f, 0.78f, 1f);
                text.raycastTarget = false;

                _text = text;
                _panelGo.SetActive(false);
                ModClass.LogInfo("[宗門面板] UI 已建立（Canvas + 自繪面板，font=" + (font == null ? "null" : font.name) +
                    " frame=" + (hasFrame ? "9-slice" : "fallback") + "）");
            }
            catch (Exception e)
            {
                ModClass.LogError("[宗門面板] EnsureUi 例外：" + e);
            }
        }
    }
}
