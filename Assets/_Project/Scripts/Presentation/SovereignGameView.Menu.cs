using System;
using System.Linq;
using SovereignOfAshes.Achievements;
using SovereignOfAshes.Audio;
using SovereignOfAshes.Presentation.Art;
using SovereignOfAshes.Session;
using SovereignOfAshes.Turns;
using UnityEngine;

namespace SovereignOfAshes.Presentation
{
    /// <summary>
    /// Parte "menus" da view: menu principal, Como jogar, Configurações e pausa. Só decide o que mostrar e chama
    /// o <see cref="SovereignBootstrapper"/> para começar, reiniciar ou encerrar a partida.
    /// As preferências (dificuldade, tela cheia, velocidade, semente) são salvas a cada mudança.
    /// </summary>
    public sealed partial class SovereignGameView
    {
        private enum UiScreen
        {
            Menu,
            HowToPlay,
            Settings,
            Achievements,
            Covenant,
            Civilization,
            Support,
            Feedback,
            Interface,
            HudParts,
            Playing,
            Paused
        }

        private const float MenuButtonHeight = 60f;

        private UiScreen _uiScreen = UiScreen.Menu;
        private UiScreen _settingsBack = UiScreen.Menu;
        private GameSettings _settings = new GameSettings();
        private ISettingsStore _store;
        private string _seedText = "0";
        private bool _captureMode;
        private bool _recordRegistered;
        private bool _newRecord;
        private string _confirmLabel;
        private float _confirmUntil;

        private GUIStyle _bodyStyle;
        private GUIStyle _hintStyle;
        private GUIStyle _epilogueStyle;

        private GUIStyle EpilogueStyle => _epilogueStyle ?? (_epilogueStyle = new GUIStyle(_theme.Label)
        {
            fontSize = GuiTheme.Px(22),
            alignment = TextAnchor.UpperCenter,
            wordWrap = true,
            fontStyle = FontStyle.Italic
        });

        private GUIStyle BodyStyle => _bodyStyle ?? (_bodyStyle = new GUIStyle(_theme.Label) { fontSize = 19, wordWrap = true });

        // Textos longos que rolam (Como jogar) usam fonte maior no celular.
        private GUIStyle _longTextStyle;

        private GUIStyle LongTextStyle => _longTextStyle ?? (_longTextStyle = new GUIStyle(HintStyle) { fontSize = GuiTheme.Px(16) });

        private GUIStyle HintStyle => _hintStyle ?? (_hintStyle = new GUIStyle(_theme.Small) { fontSize = 16, wordWrap = true });

        private bool IsMenuScreen => _uiScreen == UiScreen.Menu || _uiScreen == UiScreen.HowToPlay || _uiScreen == UiScreen.Settings || _uiScreen == UiScreen.Achievements || _uiScreen == UiScreen.Covenant || _uiScreen == UiScreen.Civilization || _uiScreen == UiScreen.Support || _uiScreen == UiScreen.Feedback || _uiScreen == UiScreen.Interface || _uiScreen == UiScreen.HudParts;

        // ------------------------------------------------------------------ Ciclo de vida

        private void InitializeMenu()
        {
            _captureMode = SovereignCaptureHarness.ReadDirectory(Environment.GetCommandLineArgs()) != null;

            // No modo de captura as preferências do jogador não são lidas nem gravadas: os prints saem sempre iguais.
            _store = _captureMode ? (ISettingsStore)new InMemorySettingsStore() : new PlayerPrefsSettingsStore();
            _settings = GameSettings.Parse(_store.Load());
            _seedText = _settings.Seed.ToString();
            InitializeAchievements();
            ApplyDisplaySettings();
            _uiScreen = _bootstrapper.Session != null ? UiScreen.Playing : UiScreen.Menu;
        }

        private void OnSessionBound()
        {
            if (_session != null)
            {
                _uiScreen = UiScreen.Playing;
                _showGrimoire = false;
                _recordRegistered = false;
                _newRecord = false;
                ResetTutorialForNewSession();

                if (_settings.GamesStarted <= 1 && IsSimpleHud)
                {
                    // Primeira partida no modo simples: a Intervenção aparece recolhida (um toque abre).
                    _settings.PanelsCollapsed |= PanelIntervention;
                }

                if (_mobileUi)
                {
                    // Na tela pequena o log e os mandamentos começam recolhidos (um toque abre).
                    _settings.PanelsCollapsed |= PanelChronicle | PanelCommandments;
                }

                StartTracking();
                BindAudio();
            }
        }

        private void OnSessionClosed()
        {
            Unbind();
            _tutorialStep = -1;
            _uiScreen = UiScreen.Menu;
            _showGrimoire = false;
        }

        private void StartGame(GameMode mode = GameMode.Standard, string covenantId = null, string civilizationId = null)
        {
            GameSettings next = _settings.Clone();
            next.Mode = mode;
            next.CovenantId = covenantId;
            next.CivilizationId = civilizationId;

            if (_settings.GamesStarted < 1000000)
            {
                _settings.GamesStarted++;
                SaveSettings();
            }

            _bootstrapper.StartNewGame(next);
        }

        private void ApplyDisplaySettings()
        {
            if (!_captureMode)
            {
#if UNITY_STANDALONE_WIN
                // Janela sem borda na resolução da área de trabalho: sem faixas pretas nem troca do modo de vídeo.
                Screen.fullScreenMode = _settings.Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
#else
                Screen.fullScreen = _settings.Fullscreen;
#endif
            }
        }

        private void SaveSettings()
        {
            _store.Save(_settings.Serialize());
        }

        private void GoToSettings()
        {
            _settingsBack = _uiScreen;
            _uiScreen = UiScreen.Settings;
        }

        private void LeaveSettings()
        {
            _uiScreen = _settingsBack == UiScreen.Paused ? UiScreen.Paused : UiScreen.Menu;
        }

        private void TogglePause()
        {
            if (_session == null || _session.Turns.State == TurnState.GameOver)
            {
                return;
            }

            _uiScreen = _uiScreen == UiScreen.Paused ? UiScreen.Playing : UiScreen.Paused;
        }

        // Usados só pelo modo de captura automática de telas.
        internal void ShowScreenForCapture(string name)
        {
            switch (name)
            {
                case "settings": _settingsBack = UiScreen.Menu; _uiScreen = UiScreen.Settings; break;
                case "howto": _uiScreen = UiScreen.HowToPlay; break;
                case "achievements": _uiScreen = UiScreen.Achievements; break;
                case "covenant": OpenCovenantChoice(GameMode.Standard); break;
                case "civilization": OpenCivilizationChoice(GameMode.Standard); break;
                case "support": _uiScreen = UiScreen.Support; break;
                case "feedback": _uiScreen = UiScreen.Feedback; break;
                case "interface": _uiScreen = UiScreen.Interface; break;
                case "parts": _uiScreen = UiScreen.HudParts; break;
                default: _uiScreen = UiScreen.Menu; break;
            }
        }

        internal void StartGameForCapture(bool endless = false) => StartGame(endless ? GameMode.Endless : GameMode.Standard);

        internal void SetPausedForCapture(bool paused)
        {
            if (_session != null)
            {
                _uiScreen = paused ? UiScreen.Paused : UiScreen.Playing;
            }
        }

        // ------------------------------------------------------------------ Primitivas

        private static readonly Color IvoryText = new Color(1f, 0.953f, 0.839f);
        private static Color ParchmentText => GuiTheme.Parchment;

        private bool MenuButton(Rect rect, string label, bool primary = false, bool quiet = false)
        {
            Vector2 mouse = Event.current != null ? Event.current.mousePosition : new Vector2(-1f, -1f);
            bool hover = rect.Contains(mouse);
            ButtonTier tier = primary ? ButtonTier.Primary : quiet ? ButtonTier.Quiet : ButtonTier.Secondary;
            float pulse = primary ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.4f) : 0f;
            _theme.ButtonSkin(rect, tier, hover, pulse);

            GUIStyle style = quiet ? _theme.LinkText : rect.height >= 80f ? _theme.ButtonTextLarge : _theme.ButtonText;
            Color textColor = primary ? IvoryText : hover ? Color.white : quiet ? GuiTheme.LinkDim : ParchmentText;

            if (quiet && hover)
            {
                textColor = GuiTheme.Gold;
            }

            // Losango dourado ao lado do texto quando o mouse está em cima.
            if (hover && !quiet)
            {
                float diamond = rect.height >= 80f ? 8f : 6f;
                _theme.Fill(new Rect(rect.x + 18f, rect.center.y - diamond * 0.5f, diamond, diamond), GuiTheme.Gold);
                _theme.Fill(new Rect(rect.xMax - 18f - diamond, rect.center.y - diamond * 0.5f, diamond, diamond), GuiTheme.Gold);
            }

            // No celular as fontes são maiores: o texto encolhe só o necessário para caber numa linha dentro do botão.
            int fontBefore = style.fontSize;
            style.fontSize = FitFontSize(style, label, rect.width - (quiet ? 8f : 36f));
            _theme.ShadowText(rect, label, style, textColor);
            style.fontSize = fontBefore;
            bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);

            if (clicked)
            {
                PlaySound(SoundId.Click);
            }

            return clicked;
        }

        private static readonly GUIContent MeasureContent = new GUIContent();

        /// <summary>
        /// Maior tamanho de fonte (no máximo o do estilo, no mínimo 60% dele) com que o texto cabe em uma linha na largura
        /// dada. Mede com a quebra de linha desligada e não cria objetos novos a cada quadro.
        /// </summary>
        private static int FitFontSize(GUIStyle style, string label, float availableWidth)
        {
            int size = style.fontSize;

            if (size <= 0 || string.IsNullOrEmpty(label) || availableWidth <= 0f)
            {
                return size;
            }

            MeasureContent.text = label;
            bool wrap = style.wordWrap;
            style.wordWrap = false;
            float width = style.CalcSize(MeasureContent).x;
            style.wordWrap = wrap;

            if (width <= availableWidth)
            {
                return size;
            }

            return Mathf.Max(Mathf.RoundToInt(size * 0.6f), Mathf.FloorToInt(size * availableWidth / width));
        }

        /// <summary>Botão de opção (grupo de escolha única): o selecionado fica dourado.</summary>
        private bool OptionButton(Rect rect, string label, bool selected)
        {
            Vector2 mouse = Event.current != null ? Event.current.mousePosition : new Vector2(-1f, -1f);
            bool hover = rect.Contains(mouse);
            _theme.ButtonSkin(rect, selected ? ButtonTier.Selected : ButtonTier.Secondary, hover && !selected);
            GUIStyle optionStyle = _theme.SmallNumber;
            int optionFontBefore = optionStyle.fontSize;
            optionStyle.fontSize = FitFontSize(optionStyle, label, rect.width - 20f);
            _theme.ShadowText(rect, label, optionStyle, selected ? Color.white : hover ? Color.white : ParchmentText);
            optionStyle.fontSize = optionFontBefore;
            bool changed = GUI.Button(rect, GUIContent.none, GUIStyle.none) && !selected;

            if (changed)
            {
                PlaySound(SoundId.Click);
            }

            return changed;
        }

        /// <summary>Botão que pede uma segunda confirmação em até 3 segundos (para ações que perdem a partida).</summary>
        private bool ConfirmButton(Rect rect, string label)
        {
            bool armed = _confirmLabel == label && Time.time < _confirmUntil;

            if (MenuButton(rect, armed ? "CLIQUE DE NOVO PARA CONFIRMAR" : label))
            {
                if (armed)
                {
                    _confirmLabel = null;
                    return true;
                }

                _confirmLabel = label;
                _confirmUntil = Time.time + 3f;
            }

            return false;
        }

        // ------------------------------------------------------------------ Telas

        private void DrawMenuFlow(float width, float height)
        {
            HandleMenuKeys();
            DrawMenuBackdrop(width, height);
            DrawMenuFoliage(width, height);

            switch (_uiScreen)
            {
                case UiScreen.HowToPlay: DrawHowToPlay(width, height); break;
                case UiScreen.Settings: DrawSettings(width, height); break;
                case UiScreen.Achievements: DrawAchievements(width, height); break;
                case UiScreen.Covenant: DrawCovenantChoice(width, height); break;
                case UiScreen.Civilization: DrawCivilizationChoice(width, height); break;
                case UiScreen.Support: DrawSupport(width, height); break;
                case UiScreen.Feedback: DrawFeedback(width, height); break;
                case UiScreen.Interface: DrawInterface(width, height); break;
                case UiScreen.HudParts: DrawHudParts(width, height); break;
                default: DrawMainMenu(width, height); break;
            }
        }

        private void HandleMenuKeys()
        {
            Event current = Event.current;

            if (current == null || current.type != EventType.KeyDown)
            {
                return;
            }

            if (current.keyCode == KeyCode.Escape)
            {
                if (_uiScreen == UiScreen.HudParts)
                {
                    _uiScreen = UiScreen.Interface;
                }
                else if (_uiScreen == UiScreen.Interface)
                {
                    _uiScreen = UiScreen.Settings;
                }
                else if (_uiScreen == UiScreen.Settings)
                {
                    LeaveSettings();
                }
                else if (_uiScreen == UiScreen.HowToPlay || _uiScreen == UiScreen.Achievements || _uiScreen == UiScreen.Covenant || _uiScreen == UiScreen.Civilization || _uiScreen == UiScreen.Support || _uiScreen == UiScreen.Feedback)
                {
                    _uiScreen = UiScreen.Menu;
                }
            }
            else if (current.keyCode == KeyCode.Return && _uiScreen == UiScreen.Menu && _session == null)
            {
                OpenCivilizationChoice(GameMode.Standard);
            }
        }

        private void DrawMenuBackdrop(float width, float height)
        {
            Texture2D painting = _art.Painting(ArtCatalog.BackdropPath);

            if (painting != null)
            {
                Color previousTint = GUI.color;
                GUI.color = GuiTheme.BackdropTint;
                CardPainter.DrawCover(new Rect(0f, 0f, width, height), painting);
                GUI.color = previousTint;
            }
            else
            {
                _theme.Fill(new Rect(0f, 0f, width, height), GuiTheme.Background);
            }

            // Escurece o conjunto e as bordas para o texto ler bem.
            float dim = GuiTheme.BackdropDim;
            _theme.Fill(new Rect(0f, 0f, width, height), new Color(0f, 0f, 0f, 0.42f * dim));
            _theme.Fill(new Rect(0f, 0f, width, 150f), new Color(0f, 0f, 0f, 0.35f * dim));
            _theme.Fill(new Rect(0f, height - 150f, width, 150f), new Color(0f, 0f, 0f, 0.45f * dim));

            if (_session == null && Event.current != null && Event.current.type == EventType.Repaint)
            {
                _embers.Update(Time.deltaTime);
            }

            _embers.Draw(width, height, _theme.White);
        }

        private void DrawMainMenu(float width, float height)
        {
            float cx = width * 0.5f;

            // Em telas mais baixas (celular) o logo e o conjunto encolhem um pouco para tudo caber sem apertar.
            float scale = Mathf.Clamp(height / 1080f, 0.8f, 1f);
            float centerY = 316f * scale;
            float logoBottom = 330f * scale;
            Texture2D logo = _art.Painting(ArtCatalog.LogoFor(GuiTheme.Palette));

            if (logo != null)
            {
                // O logo tem bordas translúcidas: respira de leve e se mistura ao fundo.
                float breathe = 1f + 0.012f * Mathf.Sin(Time.time * 1.6f);
                float baseWidth = 1180f * scale;
                float baseHeight = baseWidth / ArtCatalog.TrueAspect(logo);
                float logoWidth = baseWidth * breathe;
                float logoHeight = baseHeight * breathe;
                GUI.DrawTexture(new Rect(cx - logoWidth * 0.5f, centerY - logoHeight * 0.5f, logoWidth, logoHeight), logo, ScaleMode.StretchToFill, true);
                logoBottom = centerY + baseHeight * 0.5f;
            }
            else
            {
                _theme.ShadowText(new Rect(0f, 250f, width, 80f), "SOVEREIGN OF ASHES", _theme.Banner, GuiTheme.Gold);
                _theme.ShadowText(new Rect(0f, 330f, width, 34f), "Ecos do Trono Vazio", _theme.Centered, GuiTheme.Text);
            }

            // Vinheta escura atrás dos botões: dá contraste ao texto e liga o menu ao logo.
            _theme.FadeUp(new Rect(0f, logoBottom - 70f, width, height - logoBottom + 70f), GuiTheme.Alpha(GuiTheme.ScrimColor, 0.82f));
            DrawMenuBushes(width, height);
            _theme.Divider(cx - 170f, logoBottom + 12f, 340f);

            // Nível 1: a ação principal. Nível 2: modos e aprendizado. Nível 3: atalhos discretos.
            bool firstTime = !_settings.TutorialDone;
            float touch = _mobileUi ? 1.12f : 1f;
            float top = logoBottom + 42f;
            float primaryWidth = 540f * touch;
            var primaryRect = new Rect(cx - primaryWidth * 0.5f, top, primaryWidth, 84f * touch);
            float rowY = primaryRect.yMax + 18f;
            float half = (primaryWidth - 16f) * 0.5f;
            var leftRect = new Rect(primaryRect.x, rowY, half, 58f * touch);
            var rightRect = new Rect(primaryRect.x + half + 16f, rowY, half, 58f * touch);

            string record = _settings.BestEndlessTurn > 0 ? $"INFINITO · RECORDE {_settings.BestEndlessTurn}" : "MODO INFINITO";

            if (firstTime)
            {
                // Na primeira vez o tutorial ganha o destaque.
                if (MenuButton(primaryRect, "COMEÇAR PELO TUTORIAL", primary: true))
                {
                    StartTutorial();
                }

                if (MenuButton(leftRect, "JOGAR AGORA"))
                {
                    OpenCivilizationChoice(GameMode.Standard);
                }
            }
            else
            {
                if (MenuButton(primaryRect, "JOGAR AGORA", primary: true))
                {
                    OpenCivilizationChoice(GameMode.Standard);
                }

                if (MenuButton(leftRect, "TUTORIAL"))
                {
                    StartTutorial();
                }
            }

            if (MenuButton(rightRect, record))
            {
                OpenCivilizationChoice(GameMode.Endless);
            }

            // Atalhos: sem caixa pesada, só texto que acende ao passar o mouse.
            string trophies = $"CONQUISTAS {_achievements.UnlockedCount}/{AchievementCatalog.All.Count}";
            string[] shortcuts = { "COMO JOGAR", trophies, "CONFIGURAÇÕES" };
            float linkHeight = 46f * touch;
            float linkWidth = 218f * touch;
            float linkX = cx - (shortcuts.Length * linkWidth + (shortcuts.Length - 1) * 8f) * 0.5f;
            float linkY = leftRect.yMax + 20f;

            for (int i = 0; i < shortcuts.Length; i++)
            {
                if (MenuButton(new Rect(linkX + i * (linkWidth + 8f), linkY, linkWidth, linkHeight), shortcuts[i], quiet: true))
                {
                    switch (i)
                    {
                        case 0: _uiScreen = UiScreen.HowToPlay; break;
                        case 1: _uiScreen = UiScreen.Achievements; break;
                        default: GoToSettings(); break;
                    }
                }

                if (i < shortcuts.Length - 1)
                {
                    float sx = linkX + (i + 1) * (linkWidth + 8f) - 4f;
                    _theme.Fill(new Rect(sx - 2f, linkY + linkHeight * 0.5f - 2f, 4f, 4f), new Color(GuiTheme.Bronze.r, GuiTheme.Bronze.g, GuiTheme.Bronze.b, 0.9f));
                }
            }

            DrawUpdateBanner(width);

            // Rodapé: dados técnicos à esquerda; Feedback, Apoie e Sair como links pequenos à direita.
            string seed = _settings.Seed == 0 ? "aleatória" : _settings.Seed.ToString();
            var footer = new GUIContent($"v{Application.version}   ·   Dificuldade: {DifficultyPresets.Name(_settings.Difficulty)}   ·   Semente: {seed}");
            // Com folhagem, as moitas ocupam os cantos de baixo: o rodapé fica um pouco mais para dentro.
            float footerInset = GuiTheme.FoliageEnabled ? 235f * scale : 0f;
            _theme.ShadowText(new Rect(28f + footerInset, height - 46f, 860f, 30f), footer.text, _theme.Label, GuiTheme.LinkDim);

            string[] extras = { "FEEDBACK", "APOIE O CRIADOR", "SAIR" };
            float[] extraWidths = { 130f, 190f, 90f };
            int count = extras.Length;
#if UNITY_WEBGL
            count--; // no navegador não há como "sair"
#endif
            float extraHeight = 40f * touch;
            float x = width - 22f - footerInset;

            for (int i = count - 1; i >= 0; i--)
            {
                float w = extraWidths[i] * touch;
                x -= w;

                if (MenuButton(new Rect(x, height - extraHeight - 18f, w, extraHeight), extras[i], quiet: true))
                {
                    switch (i)
                    {
                        case 0: _uiScreen = UiScreen.Feedback; break;
                        case 1: _uiScreen = UiScreen.Support; break;
                        default:
#if !UNITY_WEBGL
                            Application.Quit();
#endif
                            break;
                    }
                }

                x -= 4f;
            }
        }

        private float _copiedUntil;

        private void DrawFeedback(float width, float height)
        {
            var panel = new Rect((width - 900f) * 0.5f, (height - 560f) * 0.5f, 900f, 560f);
            _theme.Panel(panel);
            _theme.ShadowText(new Rect(panel.x, panel.y + 18f, panel.width, 44f), "Feedback", _theme.Heading, GuiTheme.Gold);
            _theme.Divider(panel.x + 60f, panel.y + 70f, panel.width - 120f);

            string message =
                "Achou um bug, uma carta forte demais ou tem uma ideia? Conte para o criador!\n\n" +
                "1. Clique em COPIAR RELATÓRIO: ele guarda versão, dificuldade, civilização, pacto e semente da sua " +
                "última partida (nada pessoal, e nada é enviado sozinho).\n" +
                (SupportInfo.HasFeedbackChannel
                    ? "2. Clique em ABRIR O FORMULÁRIO e cole o relatório lá, contando o que aconteceu e o que você esperava."
                    : "2. Cole o relatório numa mensagem para o criador, contando o que aconteceu e o que você esperava.");

            var content = new GUIContent(message);
            float textWidth = panel.width - 140f;
            float textHeight = BodyStyle.CalcHeight(content, textWidth);
            GUI.Label(new Rect(panel.x + 70f, panel.y + 96f, textWidth, textHeight), content, BodyStyle);

            float buttonsY = panel.y + 96f + textHeight + 40f;
            bool copied = Time.unscaledTime < _reportCopiedUntil;

            float copyX = SupportInfo.HasFeedbackChannel ? panel.center.x - 330f : panel.center.x - 160f;

            if (MenuButton(new Rect(copyX, buttonsY, 320f, MenuButtonHeight), copied ? "RELATÓRIO COPIADO!" : "COPIAR RELATÓRIO", primary: !SupportInfo.HasFeedbackChannel))
            {
                int turn = _session != null ? _session.Turns.TurnNumber : 0;
                string state = _session != null ? "em jogo" : "fora de partida";
                GUIUtility.systemCopyBuffer = SupportInfo.BuildReport(Application.version, _bootstrapper.LastSettings, turn, state);
                _reportCopiedUntil = Time.unscaledTime + 2.5f;
            }

            if (SupportInfo.HasFeedbackChannel)
            {
                if (MenuButton(new Rect(panel.center.x + 10f, buttonsY, 320f, MenuButtonHeight), "ABRIR O FORMULÁRIO", primary: true))
                {
                    Application.OpenURL(SupportInfo.FeedbackUrl);
                }
            }

            if (MenuButton(new Rect(panel.center.x - 130f, panel.yMax - 84f, 260f, MenuButtonHeight), "VOLTAR"))
            {
                _uiScreen = UiScreen.Menu;
            }
        }

        private float _reportCopiedUntil;

        private void DrawSupport(float width, float height)
        {
            var panel = new Rect((width - 900f) * 0.5f, (height - 500f) * 0.5f, 900f, 500f);
            _theme.Panel(panel);
            _theme.ShadowText(new Rect(panel.x, panel.y + 18f, panel.width, 44f), "Apoie o criador", _theme.Heading, GuiTheme.Gold);
            _theme.Divider(panel.x + 60f, panel.y + 70f, panel.width - 120f);

            const string message =
                "Sovereign of Ashes é feito por uma pessoa só, com carinho e muitas noites de cinza.\n\n" +
                "O jogo é gratuito e vai continuar sendo. Se você curtiu e quiser ajudar a trazer novas civilizações, " +
                "invasores, chefes e cartas, pode deixar um apoio de qualquer valor pelo LivePix (Pix). " +
                "É totalmente opcional: jogar não depende disso.";

            var content = new GUIContent(message);
            float textWidth = panel.width - 140f;
            float textHeight = BodyStyle.CalcHeight(content, textWidth);
            GUI.Label(new Rect(panel.x + 70f, panel.y + 96f, textWidth, textHeight), content, BodyStyle);

            float buttonsY = panel.y + 96f + textHeight + 30f;
            _theme.ShadowText(new Rect(panel.x, buttonsY, panel.width, 30f), SupportInfo.DisplayUrl, _theme.Centered, GuiTheme.Gold);

            if (MenuButton(new Rect(panel.center.x - 330f, buttonsY + 46f, 320f, MenuButtonHeight), "ABRIR NO NAVEGADOR", primary: true))
            {
                Application.OpenURL(SupportInfo.DonationUrl);
            }

            bool justCopied = Time.unscaledTime < _copiedUntil;

            if (MenuButton(new Rect(panel.center.x + 10f, buttonsY + 46f, 320f, MenuButtonHeight), justCopied ? "LINK COPIADO!" : "COPIAR LINK"))
            {
                GUIUtility.systemCopyBuffer = SupportInfo.DonationUrl;
                _copiedUntil = Time.unscaledTime + 2.5f;
            }

            if (MenuButton(new Rect(panel.center.x - 130f, panel.yMax - 84f, 260f, MenuButtonHeight), "VOLTAR"))
            {
                _uiScreen = UiScreen.Menu;
            }
        }

        private Vector2 _howToScroll;

        /// <summary>Rolagem arrastando o dedo (ou o mouse) dentro da área; a roda continua funcionando.</summary>
        private static void DragScroll(Rect area, ref Vector2 scroll, float contentHeight)
        {
            Event current = Event.current;

            if (current != null && current.type == EventType.MouseDrag && current.button == 0 && area.Contains(current.mousePosition))
            {
                float max = Mathf.Max(0f, contentHeight - area.height);
                scroll.y = Mathf.Clamp(scroll.y - current.delta.y, 0f, max);
            }
        }

        private void DrawHowToPlay(float width, float height)
        {
            float panelHeight = Mathf.Min(height - 100f, 840f);
            var panel = new Rect((width - 1100f) * 0.5f, (height - panelHeight) * 0.5f, 1100f, panelHeight);
            _theme.Panel(panel);
            _theme.ShadowText(new Rect(panel.x, panel.y + 18f, panel.width, 44f), "Como jogar", _theme.Heading, GuiTheme.Gold);
            _theme.Divider(panel.x + 60f, panel.y + 70f, panel.width - 120f);

            string[,] sections =
            {
                { "Objetivo", "Mantenha o Núcleo Divino de pé por 20 turnos." },
                { "Seu turno", "Você compra 5 cartas e gasta Fé (os cristais lá em cima) para jogá-las. Em cartas com alvo, clique na carta e depois num setor destacado do tabuleiro; as de uso imediato são jogadas ao clicar. O botão direito cancela. Quando terminar, clique em ENCERRAR TURNO." },
                { "Depois do seu turno", "Os anéis giram, sua civilização combate e a Razão dela sobe, os invasores marcham um anel para dentro e novas ondas surgem. As setas no tabuleiro mostram para onde cada invasor vai." },
                { "Invasores", "Eles entram pelo setor de mesmo número no anel seguinte (os números ficam na borda do tabuleiro). Ao chegar ao Santuário Interno, atacam o Núcleo todo turno. Cartas de ataque e a sua civilização os derrubam; cada um destruído rende Fé." },
                { "Razão e heresia", "Se a Razão da civilização chegar ao máximo, ela vira herege e passa a atacar o Núcleo. Cartas como o Sermão a reduzem." },
                { "Modo infinito", "No botão MODO INFINITO as ondas nunca acabam: chegam hordas cada vez maiores e mais fortes, com a dificuldade Difícil fixa. Não existe vitória; o objetivo é bater o seu recorde de turnos." },
                { "Civilizações e anéis", "O tabuleiro tem três anéis: os Ermos (fora, terra rachada: de onde vêm os invasores), a Civilização (no meio, a vila onde vivem as civilizações) e o Santuário (dentro, o piso do templo: o último refúgio antes do Núcleo). Antes do pacto você escolhe sua civilização: Filhos da Cinza, Forjadores do Abismo, Flagelantes do Eclipse ou Eremitas do Tempo, cada uma com vantagem e preço. Durante a partida, a Intervenção Divina (painel ao lado do tabuleiro) gasta Fé para girar um anel 1 casa ou congelá-lo (ele ignora a próxima rotação): 1 por turno." },
                { "Oferendas e Pactos", "Antes de cada partida você escolhe um Pacto: uma regra especial com vantagem e preço. Durante a partida, a cada 3 turnos surge uma Oferenda Divina: escolha 1 de 3 cartas para o baralho (ou recuse e ganhe Fé). Cartas como Giro Divino giram um anel inteiro e reposicionam os invasores." },
                { "Novos invasores", "Cada invasor novo pede uma resposta: o Profanador destrói o elemento do setor; o Guardião reduz cada golpe em 2; o Corredor ignora barreiras; o Necroapóstolo cura o anel; o Flagelo explode ao morrer. No turno 10 vem um chefe sorteado (Inquisidor, Profeta do Tempo ou Colosso Carmesim) e, no 15, o Rei Herege: derrube-o antes que ele alcance o Núcleo." },
                { "Painéis", "Arraste a barrinha com três pontos no alto de um painel (Civilizações, Crônica ou Intervenção) para mudá-lo de lugar. Toque duplo na barrinha devolve o painel ao lugar padrão. A posição fica salva." },
                { "Alquimia", "As cartas Infundir criam conceitos; jogar um conceito sobre outro os funde em estruturas e seres que agem sozinhos (Forja, Golem, Santo, Espectro...). A ordem importa: aperte G para ver as receitas no Grimório." }
            };

            // Duas colunas: as seções cabem sem passar do painel.
            float columnWidth = (panel.width - 150f) * 0.5f;
            int perColumn = 6;

            // Primeiro mede cada coluna; se o texto não couber (celular, fonte maior), a área rola com o dedo ou a roda.
            float[] heights = new float[2];

            for (int i = 0; i < sections.GetLength(0); i++)
            {
                heights[i < perColumn ? 0 : 1] += 30f + LongTextStyle.CalcHeight(new GUIContent(sections[i, 1]), columnWidth) + 18f;
            }

            var view = new Rect(panel.x + 20f, panel.y + 84f, panel.width - 40f, panel.height - 84f - 100f);
            float contentHeight = Mathf.Max(heights[0], heights[1]);
            DragScroll(view, ref _howToScroll, contentHeight);
            _howToScroll = GUI.BeginScrollView(view, _howToScroll, new Rect(0f, 0f, view.width - 22f, contentHeight), false, contentHeight > view.height);
            float y = 8f;

            for (int i = 0; i < sections.GetLength(0); i++)
            {
                if (i == perColumn)
                {
                    y = 8f;
                }

                float x = 35f + (i < perColumn ? 0f : columnWidth + 40f);
                GUI.Label(new Rect(x, y, columnWidth, 28f), sections[i, 0], _theme.Title);
                y += 30f;
                var body = new GUIContent(sections[i, 1]);
                float bodyHeight = LongTextStyle.CalcHeight(body, columnWidth);
                GUI.Label(new Rect(x, y, columnWidth, bodyHeight), body, LongTextStyle);
                y += bodyHeight + 18f;
            }

            GUI.EndScrollView();

            if (MenuButton(new Rect(panel.center.x - 130f, panel.yMax - 84f, 260f, MenuButtonHeight), "VOLTAR"))
            {
                _uiScreen = UiScreen.Menu;
            }
        }

        // A paleta precisa estar pronta antes de o tabuleiro e o tema serem criados (por isso lê as preferências direto).
        private static void ApplyStoredPalette()
        {
            string[] args = Environment.GetCommandLineArgs();

            if (Array.IndexOf(args, "-sovereign-ember") >= 0)
            {
                GuiTheme.SetPalette(PaletteKind.Ember);
                return;
            }

            bool capture = SovereignCaptureHarness.ReadDirectory(args) != null;
            ISettingsStore store = capture ? (ISettingsStore)new InMemorySettingsStore() : new PlayerPrefsSettingsStore();
            GameSettings stored = GameSettings.Parse(store.Load());
            GuiTheme.SetPalette(stored.ColorTheme == 1 ? PaletteKind.Ember : PaletteKind.Emerald);
            GuiTheme.FoliageEnabled = stored.Foliage;
        }

        private void DrawInterface(float width, float height)
        {
            var panel = new Rect((width - 1080f) * 0.5f, 30f, 1080f, Mathf.Min(height - 60f, 960f));
            _theme.Panel(panel);
            _theme.ShadowText(new Rect(panel.x, panel.y + 16f, panel.width, 44f), "Interface e controles", _theme.Heading, GuiTheme.Gold);
            _theme.Divider(panel.x + 60f, panel.y + 66f, panel.width - 120f);

            float labelX = panel.x + 60f;
            float controlX = panel.x + 420f;
            float y = panel.y + 90f;

            // Tamanho da interface durante a partida.
            GUI.Label(new Rect(labelX, y + 10f, 340f, 30f), "Tamanho na partida", _theme.Title);
            string[] sizeNames = { "Menor", "Pequena", "Normal", "Grande" };

            for (int i = 0; i < sizeNames.Length; i++)
            {
                if (OptionButton(new Rect(controlX + i * 150f, y, 140f, 44f), sizeNames[i], _settings.UiScaleIndex == i))
                {
                    _settings.UiScaleIndex = i;
                    SaveSettings();
                }
            }

            GUI.Label(new Rect(controlX, y + 48f, 620f, 24f), "Vale para a tela de jogo. Menor deixa tudo mais discreto e abre espaço no tabuleiro.", HintStyle);
            y += 78f;

            // Cores do jogo: a troca é imediata.
            GUI.Label(new Rect(labelX, y + 10f, 340f, 30f), "Cores do jogo", _theme.Title);

            if (OptionButton(new Rect(controlX, y, 220f, 44f), "Esmeralda (verde)", _settings.ColorTheme == 0))
            {
                _settings.ColorTheme = 0;
                SaveSettings();
                _pendingColorTheme = 0;
            }

            if (OptionButton(new Rect(controlX + 230f, y, 220f, 44f), "Brasa (dourado)", _settings.ColorTheme == 1))
            {
                _settings.ColorTheme = 1;
                SaveSettings();
                _pendingColorTheme = 1;
            }

            GUI.Label(new Rect(controlX, y + 48f, 620f, 24f), "Troca na hora. Esmeralda é o visual novo; Brasa é o dourado de antes.", HintStyle);
            y += 78f;

            // Folhagem decorativa.
            GUI.Label(new Rect(labelX, y + 10f, 340f, 30f), "Folhagem", _theme.Title);

            if (OptionButton(new Rect(controlX, y, 220f, 44f), "Ligada", _settings.Foliage))
            {
                _settings.Foliage = true;
                GuiTheme.FoliageEnabled = true;
                SaveSettings();
            }

            if (OptionButton(new Rect(controlX + 230f, y, 220f, 44f), "Desligada", !_settings.Foliage))
            {
                _settings.Foliage = false;
                GuiTheme.FoliageEnabled = false;
                SaveSettings();
            }

            GUI.Label(new Rect(controlX, y + 48f, 620f, 24f), "Vinhas, galhos e folhas nos painéis, no menu e em volta do tabuleiro.", HintStyle);
            y += 78f;

            // Cada elemento da tela tem tamanho, visibilidade e opacidade próprios (tela à parte, com prévia).
            GUI.Label(new Rect(labelX, y + 10f, 340f, 30f), "Elementos da tela", _theme.Title);

            if (MenuButton(new Rect(controlX, y, 430f, 52f), "TAMANHO E VISIBILIDADE...", primary: true))
            {
                _uiScreen = UiScreen.HudParts;
            }

            var elementsHint = new GUIContent("Para cada painel, botão e texto da partida: menor, maior, discreto (transparente) ou oculto. " +
                "Inclui o botão ENCERRAR TURNO, as cartas, a legenda dos anéis e a faixa de turno.");
            GUI.Label(new Rect(controlX, y + 58f, 640f, HintStyle.CalcHeight(elementsHint, 640f)), elementsHint, HintStyle);
            y += 58f + HintStyle.CalcHeight(elementsHint, 640f) + 22f;

            if (MenuButton(new Rect(controlX, y, 230f, 48f), "TELA COMPLETA"))
            {
                _settings.HiddenElements = 0;
                _settings.UiScaleIndex = 2;
                _settings.ResetPartLayout();
                SaveSettings();
            }

            if (MenuButton(new Rect(controlX + 250f, y, 380f, 48f), "TELA SIMPLES (RECOMENDADA)"))
            {
                _settings.HiddenElements = SovereignOfAshes.Session.GameSettings.SimpleHud;
                _settings.UiScaleIndex = 2;
                _settings.ResetPartLayout();
                SaveSettings();
            }

            y += 60f;
            var note = new GUIContent("Mesmo com os botões ocultos: Esc pausa e G abre o Grimório. Cada painel também pode ser arrastado pela barrinha de três pontos no alto dele, e o botão − recolhe o painel. Esconder um elemento não desliga a regra do jogo, só some com o desenho.");
            GUI.Label(new Rect(labelX, y, panel.width - 120f, HintStyle.CalcHeight(note, panel.width - 120f)), note, HintStyle);

            if (MenuButton(new Rect(panel.center.x - 130f, panel.yMax - 76f, 260f, MenuButtonHeight), "VOLTAR"))
            {
                _uiScreen = UiScreen.Settings;
            }
        }

        private void DrawSettings(float width, float height)
        {
            var panel = new Rect((width - 1080f) * 0.5f, 60f, 1080f, 900f);
            _theme.Panel(panel);
            _theme.ShadowText(new Rect(panel.x, panel.y + 18f, panel.width, 44f), "Configurações", _theme.Heading, GuiTheme.Gold);
            _theme.Divider(panel.x + 60f, panel.y + 70f, panel.width - 120f);

            float labelX = panel.x + 60f;
            float controlX = panel.x + 340f;
            float y = panel.y + 110f;

            // Dificuldade.
            GUI.Label(new Rect(labelX, y + 10f, 260f, 30f), "Dificuldade", _theme.Title);

            foreach (Difficulty difficulty in (Difficulty[])Enum.GetValues(typeof(Difficulty)))
            {
                var option = new Rect(controlX + (int)difficulty * 170f, y, 160f, 48f);

                if (OptionButton(option, DifficultyPresets.Name(difficulty), _settings.Difficulty == difficulty))
                {
                    _settings.Difficulty = difficulty;
                    SaveSettings();
                }
            }

            var description = new GUIContent(DifficultyPresets.Describe(_settings.Difficulty));
            float descriptionHeight = HintStyle.CalcHeight(description, 600f);
            GUI.Label(new Rect(controlX, y + 56f, 600f, descriptionHeight), description, HintStyle);
            y += 56f + Mathf.Max(descriptionHeight, 34f) + 34f;

            // Tela cheia.
            GUI.Label(new Rect(labelX, y + 10f, 260f, 30f), "Tela cheia", _theme.Title);

            if (OptionButton(new Rect(controlX, y, 160f, 48f), "Desligada", !_settings.Fullscreen))
            {
                _settings.Fullscreen = false;
                ApplyDisplaySettings();
                SaveSettings();
            }

            if (OptionButton(new Rect(controlX + 170f, y, 160f, 48f), "Ligada", _settings.Fullscreen))
            {
                _settings.Fullscreen = true;
                ApplyDisplaySettings();
                SaveSettings();
            }

            y += 84f;

            // Velocidade das animações.
            GUI.Label(new Rect(labelX, y + 10f, 260f, 30f), "Animações", _theme.Title);

            if (OptionButton(new Rect(controlX, y, 160f, 48f), "Normal", _settings.Animation == AnimationSpeed.Normal))
            {
                _settings.Animation = AnimationSpeed.Normal;
                SaveSettings();
            }

            if (OptionButton(new Rect(controlX + 170f, y, 160f, 48f), "Rápidas", _settings.Animation == AnimationSpeed.Fast))
            {
                _settings.Animation = AnimationSpeed.Fast;
                SaveSettings();
            }

            GUI.Label(new Rect(controlX + 345f, y - 2f, 340f, 60f), "Só a velocidade da rotação dos anéis e da marcha dos invasores.", HintStyle);
            y += 84f;

            // Volumes.
            int music = DrawVolumeRow(labelX, controlX, y, "Música", _settings.MusicVolume, out bool musicChanged);

            if (musicChanged)
            {
                _settings.MusicVolume = music;
                ApplyAudioSettings();
                SaveSettings();
            }

            y += 84f;
            int effects = DrawVolumeRow(labelX, controlX, y, "Efeitos", _settings.SfxVolume, out bool effectsChanged);

            if (effectsChanged)
            {
                _settings.SfxVolume = effects;
                ApplyAudioSettings();
                SaveSettings();
                PlaySound(SoundId.CardSelect);
            }

            y += 84f;

            // Semente.
            GUI.Label(new Rect(labelX, y + 10f, 260f, 30f), "Semente", _theme.Title);
            var seedBox = new Rect(controlX, y, 220f, 48f);
            _theme.Frame(seedBox, GuiTheme.Bronze, new Color(0.10f, 0.08f, 0.11f), 3f);
            string edited = GUI.TextField(new Rect(seedBox.x + 3f, seedBox.y + 3f, seedBox.width - 6f, seedBox.height - 6f), _seedText, 9, _theme.TextInput);

            if (edited != _seedText)
            {
                _seedText = new string(edited.Where(char.IsDigit).ToArray());
                int.TryParse(_seedText, out int seed);
                _settings.Seed = seed;
                SaveSettings();
            }

            GUI.Label(new Rect(controlX + 235f, y - 4f, 450f, 60f),
                "0 = partida aleatória. Use o mesmo número para repetir exatamente a mesma partida (cartas e invasores).", HintStyle);
            y += 90f;

            string note = _settingsBack == UiScreen.Paused
                ? "Dificuldade e semente valem a partir da próxima partida."
                : "As configurações são salvas automaticamente.";
            _theme.ShadowText(new Rect(panel.x, y, panel.width, 26f), note, _theme.Centered, GuiTheme.TextDim);

            if (MenuButton(new Rect(panel.x + 420f, panel.yMax - 90f, 330f, MenuButtonHeight), "INTERFACE E CONTROLES"))
            {
                _uiScreen = UiScreen.Interface;
            }

            if (MenuButton(new Rect(panel.x + 60f, panel.yMax - 90f, 340f, MenuButtonHeight), "RESTAURAR PADRÕES"))
            {
                _settings = new GameSettings();
                _seedText = "0";
                ApplyDisplaySettings();
                ApplyAudioSettings();
                SaveSettings();
            }

            if (MenuButton(new Rect(panel.xMax - 60f - 260f, panel.yMax - 90f, 260f, MenuButtonHeight), "VOLTAR"))
            {
                LeaveSettings();
            }
        }

        private void DrawPauseMenu(float width, float height)
        {
            _theme.Fill(new Rect(0f, 0f, width, height), new Color(0f, 0f, 0f, 0.7f));

            var panel = new Rect((width - 520f) * 0.5f, 210f, 520f, 540f);
            _theme.Panel(panel);
            _theme.ShadowText(new Rect(panel.x, panel.y + 20f, panel.width, 44f), "Pausado", _theme.Heading, GuiTheme.Gold);
            _theme.Divider(panel.x + 50f, panel.y + 72f, panel.width - 100f);

            float x = panel.x + 60f;
            float w = panel.width - 120f;
            float y = panel.y + 108f;

            if (MenuButton(new Rect(x, y, w, 72f), "CONTINUAR", primary: true))
            {
                _uiScreen = UiScreen.Playing;
            }

            y += 96f;

            if (MenuButton(new Rect(x, y, w, MenuButtonHeight), "GRIMÓRIO"))
            {
                _uiScreen = UiScreen.Playing;
                _showGrimoire = true;
            }

            y += 76f;

            if (MenuButton(new Rect(x, y, w, MenuButtonHeight), "CONFIGURAÇÕES"))
            {
                GoToSettings();
            }

            y += 76f;

            if (ConfirmButton(new Rect(x, y, w, MenuButtonHeight), "REINICIAR PARTIDA"))
            {
                _bootstrapper.RestartSession();
            }

            y += 76f;

            if (ConfirmButton(new Rect(x, y, w, MenuButtonHeight), "MENU PRINCIPAL"))
            {
                _bootstrapper.CloseSession();
            }
        }
    }
}
