using SovereignOfAshes.Session;
using UnityEngine;

namespace SovereignOfAshes.Presentation
{
    /// <summary>
    /// Tamanho e visibilidade de cada elemento da tela de jogo. O jogador escolhe em Configurações &gt; Interface e controles
    /// &gt; Tamanho e visibilidade: cada elemento fica menor ou maior (60% a 140%), discreto (translúcido) ou oculto.
    /// Aqui ficam o "escopo" que aplica isso na hora de desenhar e a tela de ajuste, com uma prévia em miniatura.
    /// </summary>
    public sealed partial class SovereignGameView
    {
        // ------------------------------------------------------------------ Aplicação na tela de jogo

        /// <summary>Multiplicador de tamanho de um elemento (no tutorial tudo aparece no tamanho normal).</summary>
        private float PartScale(HudPart part) => TutorialActive ? 1f : _settings.GetPartScaleFactor(part);

        private bool PartDimmed(HudPart part) => !TutorialActive && _settings.IsPartDimmed(part);

        private struct PartScope
        {
            public Matrix4x4 Matrix;
            public Color Color;
            public float Alpha;
        }

        /// <summary>
        /// Abre o desenho de um elemento: aplica o tamanho escolhido (escala em torno de <paramref name="anchor"/>, o ponto do
        /// elemento que deve ficar parado) e a opacidade do modo discreto. Até <see cref="EndPart"/>, o código desenha
        /// com as medidas normais e não precisa saber do ajuste. Os cliques também acompanham a escala.
        /// </summary>
        /// <param name="part">Elemento.</param>
        /// <param name="anchor">Ponto fixo da escala, em coordenadas da interface.</param>
        /// <returns>O estado anterior, para devolver em <see cref="EndPart"/>.</returns>
        private PartScope BeginPart(HudPart part, Vector2 anchor)
        {
            var scope = new PartScope { Matrix = GUI.matrix, Color = GUI.color, Alpha = GuiTheme.PartAlpha };
            float scale = PartScale(part);

            if (Mathf.Abs(scale - 1f) > 0.001f)
            {
                GUI.matrix = scope.Matrix
                    * Matrix4x4.TRS(new Vector3(anchor.x, anchor.y, 0f), Quaternion.identity, new Vector3(scale, scale, 1f))
                    * Matrix4x4.TRS(new Vector3(-anchor.x, -anchor.y, 0f), Quaternion.identity, Vector3.one);
            }

            if (PartDimmed(part))
            {
                GuiTheme.PartAlpha = scope.Alpha * GameSettings.DimAlpha;
                GUI.color = new Color(scope.Color.r, scope.Color.g, scope.Color.b, scope.Color.a * GameSettings.DimAlpha);
            }

            return scope;
        }

        private static void EndPart(PartScope scope)
        {
            GUI.matrix = scope.Matrix;
            GUI.color = scope.Color;
            GuiTheme.PartAlpha = scope.Alpha;
        }

        /// <summary>O retângulo depois da escala em torno de um ponto (onde o elemento realmente aparece na tela).</summary>
        private static Rect ScaleAbout(Vector2 anchor, float scale, Rect rect) =>
            new Rect(anchor.x + (rect.x - anchor.x) * scale, anchor.y + (rect.y - anchor.y) * scale, rect.width * scale, rect.height * scale);

        private static HudPart PanelPart(int panelId) =>
            panelId == PanelIdLeft ? HudPart.Civilizations : panelId == PanelIdRight ? HudPart.Chronicle : HudPart.Intervention;

        /// <summary>
        /// Altura (nas medidas normais) de um painel: a padrão, mas sem deixar o painel ampliado invadir a mão de cartas.
        /// </summary>
        private float FitPanelHeight(HudPart part, float top, float baseHeight, float screenHeight)
        {
            float scale = Mathf.Max(0.1f, PartScale(part));
            return Mathf.Max(120f, Mathf.Min(baseHeight, (screenHeight - HandAreaHeight - 6f - top) / scale));
        }

        // ------------------------------------------------------------------ Tela "Tamanho e visibilidade"

        private struct PartRowInfo
        {
            public string Name;
            public HudPart? Part;
            public int HideBit;
            public bool CanDim;
            public bool IsGuidedTips;
            public string NormalLabel;
            public string HiddenLabel;
        }

        private static PartRowInfo Row(string name, HudPart? part, int hideBit, bool canDim, bool tips = false, string normal = "Visível", string hidden = "Oculto") =>
            new PartRowInfo { Name = name, Part = part, HideBit = hideBit, CanDim = canDim, IsGuidedTips = tips, NormalLabel = normal, HiddenLabel = hidden };

        private static readonly PartRowInfo[] PartRowList =
        {
            Row("Painel Civilizações", HudPart.Civilizations, GameSettings.HideCivilizations, true),
            Row("Painel Crônica (log)", HudPart.Chronicle, GameSettings.HideChronicle, true),
            Row("Painel Intervenção", HudPart.Intervention, GameSettings.HideIntervention, true),
            Row("Legenda dos anéis", HudPart.Legend, GameSettings.HideLegend, true),
            Row("Faixa \"TURNO N\"", HudPart.TurnBanner, GameSettings.HideTurnBanner, true),
            Row("Texto de ajuda sobre a mão", HudPart.Hints, GameSettings.HideHints, true),
            Row("Painel de dicas guiadas", HudPart.Tips, 0, true, tips: true),
            Row("Aviso de conquista", HudPart.Toasts, GameSettings.HideToasts, true),
            Row("Botões do alto (Info, Pausa, Grimório)", HudPart.TopButtons, 0, true),
            Row("Botão PAUSA", null, GameSettings.HidePauseButton, false),
            Row("Botão GRIMÓRIO", null, GameSettings.HideGrimoireButton, false),
            Row("Mandamentos", null, GameSettings.HideCommandments, false),
            Row("Pilhas de compra e descarte", null, GameSettings.HidePiles, false, normal: "Completas", hidden: "Resumo"),
            Row("Cartas da mão", HudPart.Hand, 0, false),
            Row("Botão ENCERRAR TURNO", HudPart.EndTurn, 0, false)
        };

        private Vector2 _partsScroll;
        private HudPart _partsFocus = HudPart.Civilizations;
        private static Texture2D _previewCircle;

        private bool IsRowHidden(PartRowInfo row) =>
            row.IsGuidedTips ? !_settings.GuidedTips : row.HideBit != 0 && (_settings.HiddenElements & row.HideBit) != 0;

        private void SetRowHidden(PartRowInfo row, bool hidden)
        {
            if (row.IsGuidedTips)
            {
                _settings.GuidedTips = !hidden;
            }
            else if (row.HideBit != 0)
            {
                _settings.HiddenElements = hidden ? _settings.HiddenElements | row.HideBit : _settings.HiddenElements & ~row.HideBit;
            }
        }

        private bool IsPartHiddenInSettings(HudPart part)
        {
            foreach (PartRowInfo row in PartRowList)
            {
                if (row.Part.HasValue && row.Part.Value == part)
                {
                    return IsRowHidden(row);
                }
            }

            return false;
        }

        // Usado só pelo modo de captura automática de telas.
        internal void ReplayBannerForCapture() => _bannerStart = Time.time;

        // Usado só pelo modo de captura automática de telas: um ajuste de exemplo, para o print mostrar a tela em uso.
        internal void ApplyPartDemoForCapture(bool on)
        {
            _settings.ResetPartLayout();

            if (!on)
            {
                return;
            }

            _settings.SetPartScale(HudPart.Civilizations, 80);
            _settings.SetPartScale(HudPart.Legend, 70);
            _settings.SetPartDimmed(HudPart.Legend, true);
            _settings.SetPartScale(HudPart.TurnBanner, 60);
            _settings.SetPartDimmed(HudPart.TurnBanner, true);
            _settings.SetPartScale(HudPart.Hints, 80);
            _settings.SetPartDimmed(HudPart.Hints, true);
            _settings.SetPartScale(HudPart.TopButtons, 80);
            _settings.SetPartDimmed(HudPart.TopButtons, true);
            _settings.SetPartScale(HudPart.Hand, 80);
            _settings.SetPartScale(HudPart.EndTurn, 70);
        }

        private void DrawHudParts(float width, float height)
        {
            float panelWidth = Mathf.Min(1180f, width - 40f);
            var panel = new Rect((width - panelWidth) * 0.5f, 24f, panelWidth, Mathf.Min(height - 48f, 980f));
            _theme.Panel(panel);
            _theme.ShadowText(new Rect(panel.x, panel.y + 14f, panel.width, 44f), "Tamanho e visibilidade", _theme.Heading, GuiTheme.Gold);
            _theme.Divider(panel.x + 60f, panel.y + 62f, panel.width - 120f);

            // Coluna da direita: prévia em miniatura da tela de jogo, que acompanha cada mudança.
            const float PreviewWidth = 290f;
            var preview = new Rect(panel.xMax - 24f - PreviewWidth, panel.y + 84f, PreviewWidth, PreviewWidth * 9f / 16f);
            DrawPartsPreview(preview);

            float noteY = preview.yMax + 12f;
            var legend = new GUIContent("A prévia mostra onde cada elemento fica. O que você está ajustando aparece com contorno dourado. " +
                "Discreto deixa o elemento transparente, sem tirar da tela. RESTAURAR volta todos os tamanhos ao normal.");
            GUI.Label(new Rect(preview.x, noteY, preview.width, HintStyle.CalcHeight(legend, preview.width)), legend, HintStyle);

            if (MenuButton(new Rect(preview.x, panel.yMax - 160f, preview.width, 52f), "RESTAURAR"))
            {
                _settings.ResetPartLayout();
                SaveSettings();
            }

            // Tabela rolável: elemento, visibilidade e tamanho.
            float tableX = panel.x + 24f;
            float tableWidth = preview.x - tableX - 18f;
            const float NameWidth = 270f;
            const float RowHeight = 48f;
            float visX = NameWidth + 14f;
            float sizeX = visX + 3f * 100f + 2f * 6f + 16f;

            float headerY = panel.y + 84f;
            GUI.Label(new Rect(tableX + 12f, headerY, NameWidth, 24f), "ELEMENTO", _theme.Tag);
            GUI.Label(new Rect(tableX + visX, headerY, 320f, 24f), "VISIBILIDADE", _theme.Tag);
            GUI.Label(new Rect(tableX + sizeX, headerY, 170f, 24f), "TAMANHO", _theme.Tag);

            var view = new Rect(tableX, headerY + 28f, tableWidth, panel.yMax - (headerY + 28f) - 96f);
            float contentHeight = PartRowList.Length * RowHeight + 8f;
            DragScroll(view, ref _partsScroll, contentHeight);
            _partsScroll = GUI.BeginScrollView(view, _partsScroll, new Rect(0f, 0f, tableWidth - 22f, contentHeight), false, contentHeight > view.height);
            Vector2 mouse = Event.current != null ? Event.current.mousePosition : new Vector2(-1f, -1f);

            for (int i = 0; i < PartRowList.Length; i++)
            {
                PartRowInfo row = PartRowList[i];
                float y = 4f + i * RowHeight;
                var rowRect = new Rect(0f, y - 2f, tableWidth - 22f, RowHeight - 4f);

                if (row.Part.HasValue && rowRect.Contains(mouse))
                {
                    _partsFocus = row.Part.Value;
                }

                bool focused = row.Part.HasValue && row.Part.Value == _partsFocus;
                _theme.Fill(rowRect, focused ? GuiTheme.Alpha(GuiTheme.Gold, 0.10f) : GuiTheme.Alpha(Color.black, i % 2 == 0 ? 0.16f : 0.06f));
                GUI.Label(new Rect(12f, y + 7f, NameWidth, 28f), row.Name, _theme.Label);

                bool hidden = IsRowHidden(row);
                bool dimmed = row.Part.HasValue && _settings.IsPartDimmed(row.Part.Value);
                bool canHide = row.IsGuidedTips || row.HideBit != 0;
                float x = visX;
                bool changed = false;

                if (!canHide && !row.CanDim)
                {
                    GUI.Label(new Rect(x, y + 9f, 300f, 26f), "sempre visível", HintStyle);
                }
                else
                {
                    if (OptionButton(new Rect(x, y, 100f, 38f), row.CanDim ? "Normal" : row.NormalLabel, !hidden && !dimmed))
                    {
                        SetRowHidden(row, false);

                        if (row.Part.HasValue)
                        {
                            _settings.SetPartDimmed(row.Part.Value, false);
                        }

                        changed = true;
                    }

                    x += 106f;

                    if (row.CanDim)
                    {
                        if (OptionButton(new Rect(x, y, 100f, 38f), "Discreto", !hidden && dimmed))
                        {
                            SetRowHidden(row, false);
                            _settings.SetPartDimmed(row.Part.Value, true);
                            changed = true;
                        }

                        x += 106f;
                    }

                    if (canHide && OptionButton(new Rect(x, y, 100f, 38f), row.CanDim ? "Oculto" : row.HiddenLabel, hidden))
                    {
                        SetRowHidden(row, true);
                        changed = true;
                    }
                }

                if (row.Part.HasValue)
                {
                    HudPart part = row.Part.Value;
                    int percent = _settings.GetPartScale(part);
                    float sx = sizeX;

                    if (OptionButton(new Rect(sx, y, 40f, 38f), "-", false) && percent > GameSettings.MinPartScale)
                    {
                        _settings.SetPartScale(part, percent - GameSettings.PartScaleStep);
                        changed = true;
                    }

                    _theme.ShadowText(new Rect(sx + 42f, y, 70f, 38f), percent + "%", _theme.SmallNumber, percent == 100 ? GuiTheme.Parchment : GuiTheme.Gold);

                    if (OptionButton(new Rect(sx + 114f, y, 40f, 38f), "+", false) && percent < GameSettings.MaxPartScale)
                    {
                        _settings.SetPartScale(part, percent + GameSettings.PartScaleStep);
                        changed = true;
                    }

                    if (changed)
                    {
                        _partsFocus = part;
                    }
                }

                if (changed)
                {
                    SaveSettings();
                }
            }

            GUI.EndScrollView();

            if (MenuButton(new Rect(panel.center.x - 130f, panel.yMax - 84f, 260f, MenuButtonHeight), "VOLTAR"))
            {
                _uiScreen = UiScreen.Interface;
            }
        }

        // Miniatura da tela de jogo (1920x1080 lógicos): cada elemento é um retângulo no tamanho, no lugar e na opacidade reais.
        private void DrawPartsPreview(Rect box)
        {
            if (_previewCircle == null)
            {
                _previewCircle = MakeCircleTexture();
            }

            float k = box.width / 1920f;
            _theme.Frame(box, GuiTheme.Bronze, new Color(0.04f, 0.06f, 0.07f), 2f);

            Rect P(Rect logical) => new Rect(box.x + logical.x * k, box.y + logical.y * k, logical.width * k, logical.height * k);

            // Tabuleiro: três anéis e o Núcleo.
            var center = new Vector2(960f, 410f);
            DrawPreviewDisc(P, center, 330f, GuiTheme.RingColors(2).Mid);
            DrawPreviewDisc(P, center, 262f, GuiTheme.RingColors(1).Mid);
            DrawPreviewDisc(P, center, 192f, GuiTheme.RingColors(0).Mid);
            DrawPreviewDisc(P, center, 92f, new Color(0.85f, 0.45f, 0.12f));

            _theme.Fill(P(new Rect(0f, 0f, 1920f, 64f)), new Color(0.10f, 0.13f, 0.14f, 1f));

            void Item(HudPart part, Rect logical, Vector2 anchor, Color color)
            {
                if (IsPartHiddenInSettings(part))
                {
                    return;
                }

                Rect shown = ScaleAbout(anchor, _settings.GetPartScaleFactor(part), logical);
                float alpha = _settings.IsPartDimmed(part) ? GameSettings.DimAlpha : 1f;
                Rect p = P(shown);
                _theme.Fill(p, new Color(color.r, color.g, color.b, 0.92f * alpha));
                _theme.Outline(p, new Color(1f, 1f, 1f, 0.30f * alpha), 1f);

                if (part == _partsFocus)
                {
                    _theme.Outline(new Rect(p.x - 2f, p.y - 2f, p.width + 4f, p.height + 4f), GuiTheme.Gold, 2f);
                }
            }

            var panelColor = new Color(0.20f, 0.28f, 0.27f);
            var textColor = new Color(0.62f, 0.60f, 0.50f);
            var buttonColor = new Color(0.30f, 0.34f, 0.30f);

            float panelTop = TopBarHeight + 12f + HandleHeight;
            Item(HudPart.Civilizations, new Rect(14f, panelTop, 340f, 690f), new Vector2(14f, panelTop), panelColor);
            Item(HudPart.Chronicle, new Rect(1566f, panelTop, 340f, 690f), new Vector2(1906f, panelTop), panelColor);
            Item(HudPart.Intervention, new Rect(412f, 270f, 196f, 282f), new Vector2(412f, 270f), new Color(0.26f, 0.24f, 0.18f));
            Item(HudPart.Legend, new Rect(1334f, 320f, 222f, 182f), new Vector2(1334f, 320f), new Color(0.22f, 0.20f, 0.20f));
            Item(HudPart.TurnBanner, new Rect(368f, 355f, 1184f, 110f), new Vector2(960f, 410f), new Color(0.55f, 0.46f, 0.20f));
            Item(HudPart.Tips, new Rect(620f, 78f, 680f, 190f), new Vector2(960f, 78f), new Color(0.24f, 0.30f, 0.34f));
            Item(HudPart.Toasts, new Rect(730f, 70f, 460f, 74f), new Vector2(960f, 70f), new Color(0.42f, 0.34f, 0.14f));
            Item(HudPart.Hints, new Rect(560f, 790f, 800f, 26f), new Vector2(960f, 816f), textColor);

            foreach (Rect button in new[] { new Rect(1472f, 10f, 140f, 44f), new Rect(1620f, 10f, 96f, 44f), new Rect(1696f + 28f, 10f, 180f, 44f) })
            {
                Item(HudPart.TopButtons, button, new Vector2(1904f, 10f), buttonColor);
            }

            for (int card = 0; card < 5; card++)
            {
                Item(HudPart.Hand, new Rect(475f + card * 198f, 824f, 178f, 240f), new Vector2(960f, 1064f), new Color(0.46f, 0.36f, 0.20f));
            }

            Item(HudPart.EndTurn, new Rect(1658f, 970f, 240f, 80f), new Vector2(1898f, 1050f), new Color(0.50f, 0.20f, 0.14f));
        }

        private void DrawPreviewDisc(System.Func<Rect, Rect> map, Vector2 center, float radius, Color color)
        {
            Rect r = map(new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f));
            _theme.Image(r, _previewCircle, new Color(color.r * 0.75f, color.g * 0.75f, color.b * 0.75f, 1f));
        }

        private static Texture2D MakeCircleTexture()
        {
            const int Size = 64;
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "preview-circle"
            };

            var pixels = new Color[Size * Size];

            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(Size * 0.5f, Size * 0.5f)) / (Size * 0.5f);
                    pixels[y * Size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((1f - d) * Size * 0.5f));
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }
}
