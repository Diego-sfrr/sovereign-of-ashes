using System.Collections.Generic;
using System.Text;
using SovereignOfAshes.Alchemy;
using SovereignOfAshes.Alchemy.Effects;
using SovereignOfAshes.Board;
using SovereignOfAshes.Audio;
using SovereignOfAshes.Cards;
using SovereignOfAshes.Civilization;
using SovereignOfAshes.Core;
using SovereignOfAshes.Invaders;
using SovereignOfAshes.Presentation.Art;
using SovereignOfAshes.Presentation.Fx;
using SovereignOfAshes.Rules;
using SovereignOfAshes.Session;
using SovereignOfAshes.Turns;
using UnityEngine;

namespace SovereignOfAshes.Presentation
{
    /// <summary>
    /// Interface jogável sem configuração: tabuleiro texturizado (malhas geradas), arte em pixel art,
    /// cartas ilustradas, efeitos (números flutuantes, partículas, tremor, brasas) e HUD em IMGUI.
    /// <para>Uso: adicione este componente a um GameObject vazio e aperte Play.</para>
    /// <para>Toda regra vive na <see cref="GameSession"/>; esta classe só lê estado e chama ações.</para>
    /// </summary>
    [RequireComponent(typeof(SovereignBootstrapper))]
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    public sealed partial class SovereignGameView : MonoBehaviour
    {
        private const float ReferenceHeight = 1080f;
        private const float CardWidth = 178f;
        private const float CardHeight = 240f;

        // Medidas do HUD: no celular tudo fica mais compacto (a tela é pequena e o dedo é grosso).
        private float SidePanelWidth => _mobileUi ? 300f : 340f;
        private float TopBarHeight => _mobileUi ? 56f : 64f;
        private float HandAreaHeight => _mobileUi ? 232f : 290f;

        /// <summary>Escala em que as cartas da mão são desenhadas (o layout interno da carta é sempre 178x240).</summary>
        private float HandCardScale => (_mobileUi ? 0.74f : 1f) * PartScale(SovereignOfAshes.Session.HudPart.Hand);

        private float HandCardWidth => CardWidth * HandCardScale;
        private float HandCardHeight => CardHeight * HandCardScale;
        private float CardSpacing => _mobileUi ? 12f : 20f;
        private const float LineHeight = 22f;
        private const float LineStep = 24f;
        private const int LogLines = 24;
        private const float BannerDuration = 1.7f;

        private static Color InnerRingTint => GuiTheme.InnerRingTint;
        private static Color MiddleRingTint => GuiTheme.MiddleRingTint;
        private static Color OuterRingTint => GuiTheme.OuterRingTint;
        private static Color TargetTint => GuiTheme.TargetTint;

        [Header("Câmera")]
        [SerializeField] private float _cameraSize = 6.9f;
        [SerializeField] private float _cameraOffsetY = -1.45f;

        [Header("Animação")]
        [Tooltip("Velocidade da rotação visual dos anéis, em casas por segundo.")]
        [SerializeField, Min(0.1f)] private float _rotationSpeed = 2.2f;

        [Tooltip("Velocidade da marcha visual dos invasores, em unidades por segundo.")]
        [SerializeField, Min(0.1f)] private float _invaderSpeed = 3.2f;

        private readonly Dictionary<int, InvaderVisual> _invaderVisuals = new Dictionary<int, InvaderVisual>();
        private readonly Dictionary<int, int> _lastInvaderHealth = new Dictionary<int, int>();
        private readonly Dictionary<int, float> _invaderHitTime = new Dictionary<int, float>();
        private readonly HashSet<TectonicSector> _validTargets = new HashSet<TectonicSector>();
        private readonly List<int> _staleIds = new List<int>();
        private readonly StringBuilder _text = new StringBuilder();
        private readonly FloatingTextFx _floatingText = new FloatingTextFx();
        private readonly PuffFx _puffs = new PuffFx();
        private readonly EmberFx _embers = new EmberFx(60);
        private readonly ScreenShake _shake = new ScreenShake();

        private SovereignBootstrapper _bootstrapper;
        private GameSession _session;
        private BoardLayout _layout;
        private bool _firstFrameLogged;
        private BoardRenderer _board;
        private ArtLibrary _art;
        private BoardSkin _skin;
        private GuiTheme _theme;
        private Camera _camera;
        private Vector3 _cameraBase;
        private float[] _visualOffsets;
        private float[] _targetOffsets;
        private float _zoomStartX;
        private float _zoomBaseY;
        private float _zoomWidth;
        private int _selectedCard = -1;
        private int _hoveredCard = -1;
        private TectonicSector _hovered;
        private string _hint = string.Empty;
        private float _hintUntil;
        private float _guiScale = 1f;
        private bool _showGrimoire;
        private Vector2 _grimoireScroll;
        private int _lastCoreHealth;
        private int _lastFaith;
        private int _lastTurn;
        private float _bannerStart = -10f;
        private Vector2 _faithGuiPosition = new Vector2(700f, 40f);

        private struct InvaderVisual
        {
            public Vector2 Position;
            public RingType Ring;
        }

        /// <summary>Partida exibida.</summary>
        internal GameSession Session => _session;

        private bool IsAnimating
        {
            get
            {
                if (_visualOffsets == null)
                {
                    return false;
                }

                for (int i = 0; i < _visualOffsets.Length; i++)
                {
                    if (Mathf.Abs(_visualOffsets[i] - _targetOffsets[i]) > 0.001f)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>Seleciona uma carta da mão (usado pelo modo de captura automática).</summary>
        /// <param name="handIndex">Índice na mão.</param>
        internal void SelectCardForCapture(int handIndex) => _selectedCard = handIndex;

        /// <summary>Abre ou fecha o Grimório (usado pelo modo de captura automática).</summary>
        /// <param name="open">Se deve ficar aberto.</param>
        internal void SetGrimoireOpen(bool open)
        {
            _showGrimoire = open;
            _grimoireScroll = Vector2.zero;
        }

        internal void SetGrimoireScroll(float y) => _grimoireScroll = new Vector2(0f, y);

        /// <summary>Limpa a seleção (usado pelo modo de captura automática).</summary>
        internal void ClearSelection() => _selectedCard = -1;

        private void Start()
        {
            float t0 = Time.realtimeSinceStartup;
            _bootstrapper = GetComponent<SovereignBootstrapper>();
            DetectMobileUi();
            ApplyStoredPalette();
            _bootstrapper.SessionCreated += Bind;
            _bootstrapper.SessionClosed += OnSessionClosed;
            _art = new ArtLibrary();
            _skin = CreateSkin(_art);
            float t1 = Time.realtimeSinceStartup;
            SetupCamera();
            InitializeMenu();
            InitializeAudio();
            StartCoroutine(CheckForUpdate());
            float t2 = Time.realtimeSinceStartup;
            Bind(_bootstrapper.Session);
            SovereignCaptureHarness.AttachIfRequested(gameObject);
            Debug.Log($"[Inicio] Start começou em {t0:F2}s; arte e tabuleiro {t1 - t0:F2}s; câmera/menu/áudio {t2 - t1:F2}s; concluído em {Time.realtimeSinceStartup:F2}s");
        }

        private void OnDestroy()
        {
            if (_bootstrapper != null)
            {
                _bootstrapper.SessionCreated -= Bind;
                _bootstrapper.SessionClosed -= OnSessionClosed;
            }

            Unbind();
            _audio?.Dispose();
            _theme?.Dispose();
            _art?.Dispose();
        }

        // ------------------------------------------------------------------ Ligação com a partida

        private static BoardSkin CreateSkin(ArtLibrary art)
        {
            var rings = new[]
            {
                art.CreateZoneTerrain(0, 64, GuiTheme.RingColors(0).Dark, GuiTheme.RingColors(0).Mid, GuiTheme.RingColors(0).Light, 11),
                art.CreateZoneTerrain(1, 64, GuiTheme.RingColors(1).Dark, GuiTheme.RingColors(1).Mid, GuiTheme.RingColors(1).Light, 23),
                art.CreateZoneTerrain(2, 64, GuiTheme.RingColors(2).Dark, GuiTheme.RingColors(2).Mid, GuiTheme.RingColors(2).Light, 37)
            };

            // Fundo pintado (Resources/UI/backdrop); sem ele, o degradê roxo de antes.
            Texture2D backdrop = art.Painting(ArtCatalog.BackdropPath)
                ?? art.CreateVignette(128, new Color(0.16f, 0.09f, 0.16f), new Color(0.015f, 0.01f, 0.02f));
            return new BoardSkin(rings, backdrop, art.CreateGlow(128, Color.white));
        }

        private void Bind(GameSession session)
        {
            Unbind();
            _session = session;

            if (_session == null)
            {
                return;
            }

            _layout = new BoardLayout(_session.Board.SectorsPerRing, _session.Board.Rings.Count);
            _board = new BoardRenderer(_layout, transform, _skin);
            _board.SetBackdropTint(GuiTheme.BoardBackdropTint);

            int ringCount = _session.Board.Rings.Count;
            _visualOffsets = new float[ringCount];
            _targetOffsets = new float[ringCount];

            for (int i = 0; i < ringCount; i++)
            {
                _visualOffsets[i] = _session.Board.Rings[i].RotationOffset;
                _targetOffsets[i] = _visualOffsets[i];
            }

            _invaderVisuals.Clear();
            _lastInvaderHealth.Clear();
            _invaderHitTime.Clear();
            _selectedCard = -1;
            _lastCoreHealth = _session.DivineCore.CurrentHealth;
            _lastFaith = _session.Faith.Current;
            _lastTurn = _session.Turns.TurnNumber;
            _session.Board.RingRotated += OnRingRotated;
            _session.ElementEffects.EffectTriggered += OnElementEffect;
            CreateForecaster();
            ResetResourceAnimation();
            OnSessionBound();
        }

        private void Unbind()
        {
            if (_session != null)
            {
                _session.Board.RingRotated -= OnRingRotated;
                _session.ElementEffects.EffectTriggered -= OnElementEffect;
            }

            UnbindAudio();
            _tracker?.Dispose();
            _tracker = null;
            _board?.Dispose();
            _board = null;
            _session = null;
        }

        private void OnElementEffect(ElementEffectReport report)
        {
            // O setor continua com Anel/Placa mesmo que o elemento tenha acabado de desmoronar.
            _puffs.Burst(GetPlateCenter(report.Sector), report.IsBeneficial ? GuiTheme.Gold : GuiTheme.Bad, 10);
        }

        private void OnRingRotated(RingType ring, int delta)
        {
            _targetOffsets[(int)ring] += delta;
        }

        private void SetupCamera()
        {
            _camera = Camera.main;

            if (_camera == null)
            {
                var cameraObject = new GameObject("Main Camera (gerada)");
                cameraObject.tag = "MainCamera";
                _camera = cameraObject.AddComponent<Camera>();
            }

            if (_camera.GetComponent<AudioListener>() == null)
            {
                _camera.gameObject.AddComponent<AudioListener>(); // sem "ouvido" na cena o Unity não toca nada
            }

            _camera.orthographic = true;
            _camera.orthographicSize = _cameraSize;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = GuiTheme.Background;
            _cameraBase = new Vector3(0f, _cameraOffsetY, -10f);
            _camera.transform.position = _cameraBase;
            _camera.transform.rotation = Quaternion.identity;
        }

        // ------------------------------------------------------------------ Atualização do mundo

        private void Update()
        {
            TrackPerformance();
            TickUpdate();
            if (_session == null || _board == null)
            {
                return;
            }

            float deltaTime = Time.deltaTime;
            DetectChanges();
            AnimateRings(deltaTime);
            AnimateInvaders(deltaTime);

            _floatingText.Update(deltaTime);
            _puffs.Update(deltaTime);
            _embers.Update(deltaTime);
            Vector2 shake = _shake.Update(deltaTime, 0.35f);
            _camera.transform.position = new Vector3(_cameraBase.x + shake.x, _cameraBase.y + shake.y, _cameraBase.z);

            UpdateWorldDecor();
            UpdateResourceAnimation(deltaTime);
            RefreshValidTargets();
            PaintBoard();
        }

        private void DetectChanges()
        {
            // Invasores feridos ou destruídos.
            _staleIds.Clear();
            _staleIds.AddRange(_lastInvaderHealth.Keys);

            foreach (InvaderEntity invader in _session.Invaders.Invaders)
            {
                _staleIds.Remove(invader.Id);

                if (_lastInvaderHealth.TryGetValue(invader.Id, out int previous) && invader.CurrentHealth < previous
                    && _invaderVisuals.TryGetValue(invader.Id, out InvaderVisual visual))
                {
                    _floatingText.Spawn(visual.Position, true, $"-{previous - invader.CurrentHealth}", GuiTheme.Bad);
                    _invaderHitTime[invader.Id] = Time.time;
                }

                _lastInvaderHealth[invader.Id] = invader.CurrentHealth;
            }

            foreach (int id in _staleIds)
            {
                if (_invaderVisuals.TryGetValue(id, out InvaderVisual visual))
                {
                    _puffs.Burst(visual.Position, new Color(0.55f, 0.5f, 0.6f), 22);
                    _puffs.Burst(visual.Position, GuiTheme.Gold, 8);
                }

                _lastInvaderHealth.Remove(id);
                _invaderHitTime.Remove(id);
            }

            // Núcleo.
            int core = _session.DivineCore.CurrentHealth;

            if (core < _lastCoreHealth)
            {
                _floatingText.Spawn(Vector2.zero, true, $"-{_lastCoreHealth - core}", GuiTheme.Bad, 1.6f);
                _puffs.Burst(Vector2.zero, GuiTheme.Bad, 16);
                _shake.Add(0.55f);
            }
            else if (core > _lastCoreHealth)
            {
                _floatingText.Spawn(Vector2.zero, true, $"+{core - _lastCoreHealth}", GuiTheme.Good, 1.6f);
                _puffs.Burst(Vector2.zero, GuiTheme.Good, 14);
            }

            if (core != _lastCoreHealth)
            {
                NoteCoreChange(_lastCoreHealth, core);
            }

            _lastCoreHealth = core;

            // Fé.
            int faith = _session.Faith.Current;

            if (faith != _lastFaith)
            {
                NoteFaithChange(_lastFaith, faith);
                int delta = faith - _lastFaith;
                _floatingText.Spawn(_faithGuiPosition + new Vector2(0f, 96f), false,
                    delta > 0 ? $"+{delta} Fé" : $"{delta} Fé", delta > 0 ? GuiTheme.FaithColor : GuiTheme.TextDim);
                _lastFaith = faith;
            }

            // Novo turno.
            if (_session.Turns.TurnNumber != _lastTurn)
            {
                _lastTurn = _session.Turns.TurnNumber;
                _bannerStart = Time.time;
            }
        }

        private void AnimateRings(float deltaTime)
        {
            float step = _rotationSpeed * _settings.AnimationMultiplier * deltaTime;

            for (int i = 0; i < _visualOffsets.Length; i++)
            {
                _visualOffsets[i] = Mathf.MoveTowards(_visualOffsets[i], _targetOffsets[i], step);
                _board.SetRingRotation(i, _visualOffsets[i]);
            }
        }

        private void AnimateInvaders(float deltaTime)
        {
            float step = _invaderSpeed * _settings.AnimationMultiplier * deltaTime;
            _staleIds.Clear();
            _staleIds.AddRange(_invaderVisuals.Keys);

            foreach (InvaderEntity invader in _session.Invaders.Invaders)
            {
                if (invader.Sector == null)
                {
                    continue;
                }

                Vector2 target = GetPlateCenter(invader.Sector);
                _staleIds.Remove(invader.Id);

                if (!_invaderVisuals.TryGetValue(invader.Id, out InvaderVisual visual))
                {
                    // Recém-chegado: entra vindo de fora do tabuleiro.
                    visual.Position = target * 1.3f;
                    visual.Ring = invader.Sector.Ring;
                }

                if (visual.Ring == invader.Sector.Ring && Vector2.Distance(visual.Position, target) < 0.75f)
                {
                    visual.Position = target; // mesmo anel: acompanha a rotação da placa
                }
                else
                {
                    visual.Position = Vector2.MoveTowards(visual.Position, target, step);

                    if (Vector2.Distance(visual.Position, target) < 0.01f)
                    {
                        visual.Ring = invader.Sector.Ring;
                    }
                }

                _invaderVisuals[invader.Id] = visual;
            }

            foreach (int id in _staleIds)
            {
                _invaderVisuals.Remove(id);
            }
        }

        private void RefreshValidTargets()
        {
            _validTargets.Clear();

            if (_selectedCard < 0)
            {
                return;
            }

            if (_selectedCard >= _session.Deck.Hand.Count || !_session.Player.CanAct)
            {
                _selectedCard = -1;
                return;
            }

            foreach (TectonicSector sector in _session.Board.GetAllSectors())
            {
                if (_session.Player.Preview(_selectedCard, sector) == CardPlayOutcome.Played)
                {
                    _validTargets.Add(sector);
                }
            }
        }

        private void PaintBoard()
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 5f);
            bool selecting = _selectedCard >= 0;

            foreach (TectonicSector sector in _session.Board.GetAllSectors())
            {
                Color color = GetRingTint(sector.Ring);

                if (selecting)
                {
                    color = _validTargets.Contains(sector)
                        ? Color.Lerp(color, TargetTint, 0.45f + 0.35f * pulse) * 1.15f
                        : color * 0.45f;
                }

                if (ReferenceEquals(sector, _hovered))
                {
                    color = Color.Lerp(color, Color.white, 0.25f);
                }

                color.a = 1f;
                _board.SetSectorColor((int)sector.Ring, sector.PlateIndex, color);
            }

            float health = (float)_session.DivineCore.CurrentHealth / _session.DivineCore.MaxHealth;
            var critical = new Color(0.55f, 0.07f, 0.06f);
            var warning = new Color(0.90f, 0.52f, 0.10f);
            Color core = health < 0.5f
                ? Color.Lerp(critical, warning, health * 2f)
                : Color.Lerp(warning, GuiTheme.CoreHealthy, (health - 0.5f) * 2f);
            core = Color.Lerp(core, Color.white, 0.12f * pulse);
            core.a = 1f;
            _board.SetCoreColor(core);
        }

        // ------------------------------------------------------------------ HUD

        private void OnGUI()
        {
            DrawGuiContent();

            if (_theme != null)
            {
                DrawAchievementToast(Screen.width / _guiScale);
            }
        }

        private void DrawGuiContent()
        {
            if (!_firstFrameLogged && Event.current != null && Event.current.type == EventType.Repaint)
            {
                _firstFrameLogged = true;
                Debug.Log($"[Inicio] primeiro quadro da interface em {Time.realtimeSinceStartup:F2}s");
            }

            if (_pendingColorTheme >= 0)
            {
                ApplyColorThemeNow(_pendingColorTheme);
                _pendingColorTheme = -1;
            }

            if (_theme == null)
            {
                _theme = new GuiTheme();
            }

            // No celular a interface é ampliada: o zoom depende da tela (menus longos precisam de mais altura).
            _uiZoom = CurrentUiZoom();
            float height = ReferenceHeight / _uiZoom;
            _guiScale = Screen.height / height;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(_guiScale, _guiScale, 1f));
            float width = Screen.width / _guiScale;

            if (_session == null || IsMenuScreen)
            {
                DrawMenuFlow(width, height);
                return;
            }

            HandleKeys();
            UpdateHover(width, height);

            _embers.Draw(width, height, _theme.White);
            DrawBoardOverlay();
            _puffs.Draw(WorldToGui, _theme.White);

            DrawTopBar(width);
            DrawGameFoliage(width);
            float panelHeight = height - TopBarHeight - HandAreaHeight - 20f;
            _panelsLocked = _uiScreen != UiScreen.Playing || _showGrimoire || ShouldShowOffer
                || _session.Turns.State == TurnState.GameOver || _gameOverPreview.HasValue;

            // Painéis que o jogador pode arrastar para onde quiser (a barrinha fica no alto de cada um).
            float sideTop = TopBarHeight + 12f + HandleHeight;
            var leftBasis = new Rect(14f, sideTop, SidePanelWidth,
                FitPanelHeight(SovereignOfAshes.Session.HudPart.Civilizations, sideTop, panelHeight - HandleHeight, height));
            Rect left = PlacePanel(PanelIdLeft, leftBasis, width, height, SovereignOfAshes.Session.HudPart.Civilizations, leftBasis.position);

            if (Hidden(SovereignOfAshes.Session.GameSettings.HideCivilizations))
            {
                _panelRects[PanelIdLeft] = Rect.zero;
            }
            else
            {
                PartScope leftScope = BeginPart(SovereignOfAshes.Session.HudPart.Civilizations, leftBasis.position);
                DrawPanelHandle(PanelIdLeft, leftBasis, left);
                DrawLeftPanel(left);
                EndPart(leftScope);
            }

            var rightBasis = new Rect(width - SidePanelWidth - 14f, sideTop, SidePanelWidth,
                FitPanelHeight(SovereignOfAshes.Session.HudPart.Chronicle, sideTop, panelHeight - HandleHeight, height));
            var rightAnchor = new Vector2(rightBasis.xMax, rightBasis.y);
            Rect right = PlacePanel(PanelIdRight, rightBasis, width, height, SovereignOfAshes.Session.HudPart.Chronicle, rightAnchor);

            if (Hidden(SovereignOfAshes.Session.GameSettings.HideChronicle))
            {
                _panelRects[PanelIdRight] = Rect.zero;
            }
            else
            {
                PartScope rightScope = BeginPart(SovereignOfAshes.Session.HudPart.Chronicle, rightAnchor);
                DrawPanelHandle(PanelIdRight, rightBasis, right);
                DrawRightPanel(right);
                EndPart(rightScope);
            }

            DrawRingLegend(width);
            DrawTurnBanner(width);
            _floatingText.Draw(WorldToGui, _theme.FloatText);

            if (_session.Turns.State == TurnState.GameOver || _gameOverPreview.HasValue)
            {
                DrawGameOver(width, height);
                return;
            }

            if (_uiScreen == UiScreen.Paused)
            {
                DrawPauseMenu(width, height);
                return; // modal: nada do jogo recebe cliques enquanto pausado
            }

            if (_showGrimoire)
            {
                DrawGrimoire(width);
                return; // modal: a mão e o tabuleiro não recebem cliques enquanto o Grimório está aberto
            }

            DrawHand(width, height);
            DrawHint(width, height);
            DrawRingControl(width);
            DrawTutorial(width, height);
            DrawGuidedTips(width, height);
            DrawCardZoom(_zoomStartX, _zoomBaseY, _zoomWidth); // por cima dos painéis

            if (ShouldShowOffer)
            {
                DrawRewardOffer(width, height);
                return; // modal: a Oferenda Divina precisa de uma decisão antes de continuar
            }

            DrawSectorTooltip();
            HandleBoardClick(width, height);
        }

        private void HandleKeys()
        {
            Event current = Event.current;

            if (current == null || current.type != EventType.KeyDown)
            {
                return;
            }

            if (current.keyCode == KeyCode.G)
            {
                _showGrimoire = !_showGrimoire;
            }
            else if (current.keyCode == KeyCode.Escape)
            {
                if (_showGrimoire)
                {
                    _showGrimoire = false;
                }
                else
                {
                    TogglePause();
                }
            }
        }

        private void DrawGrimoire(float width)
        {
            const float panelWidth = 1020f;
            const float iconSize = 52f;
            const float textX = 230f;
            float x = (width - panelWidth) * 0.5f;
            float y = 96f;

            var catalog = _session.Recipes as IAlchemyRecipeCatalog;
            int rows = catalog != null ? catalog.Recipes.Count : 0;

            // Altura: cabeçalho + linhas (medidas pelo texto) + rodapé.
            float contentHeight = 0f;
            var rowHeights = new float[rows];

            for (int i = 0; i < rows; i++)
            {
                rowHeights[i] = MeasureGrimoireRow(catalog.Recipes[i], panelWidth - textX - 28f);
                contentHeight += rowHeights[i];
            }

            // A lista rola dentro do painel: com 19 receitas ela não cabe na tela.
            float panelHeight = Mathf.Min(96f + contentHeight + 78f, CurrentHeight - 2f * y);
            var panel = new Rect(x, y, panelWidth, panelHeight);
            _theme.Fill(new Rect(0f, 0f, width, CurrentHeight), new Color(0f, 0f, 0f, 0.7f));
            _theme.Panel(panel);

            GUI.Label(new Rect(panel.x + 28f, panel.y + 18f, panel.width - 56f, 32f), "Grimório da Alquimia", _theme.Title);
            GUI.Label(new Rect(panel.x + 28f, panel.y + 48f, panel.width - 56f, 40f),
                "Jogue um conceito sobre o elemento que já está no setor. A ordem importa: o elemento do setor + o conceito da carta. " +
                "Elementos criados agem sozinhos, no fim de cada turno.", _theme.Small);

            var viewRect = new Rect(panel.x, panel.y + 96f, panel.width, panel.height - 96f - 78f);
            var contentRect = new Rect(0f, 0f, panel.width - 24f, contentHeight);
            DragScroll(viewRect, ref _grimoireScroll, contentHeight);
            _grimoireScroll = GUI.BeginScrollView(viewRect, _grimoireScroll, contentRect, false, contentHeight > viewRect.height);
            float rowY = 0f;
            float left = 0f;

            if (catalog == null)
            {
                GUI.Label(new Rect(left + 28f, rowY, panel.width - 56f, 26f), "Esta fonte de receitas não pode ser listada.", _theme.Label);
            }

            for (int i = 0; i < rows; i++)
            {
                IAlchemyRecipe recipe = catalog.Recipes[i];
                float rowHeight = rowHeights[i];
                _theme.Fill(new Rect(left + 20f, rowY, panel.width - 40f, 2f), new Color(GuiTheme.Bronze.r, GuiTheme.Bronze.g, GuiTheme.Bronze.b, 0.5f));

                float iy = rowY + (rowHeight - iconSize) * 0.5f;
                float ix = left + 30f;
                _theme.Image(new Rect(ix, iy, iconSize, iconSize), _art.Element(recipe.Reagent), Color.white);
                _theme.ShadowText(new Rect(ix + iconSize, iy, 26f, iconSize), "+", _theme.Number, GuiTheme.Gold);
                _theme.Image(new Rect(ix + iconSize + 26f, iy, iconSize, iconSize), _art.Sprite(ArtCatalog.ForConcept(recipe.Catalyst)), Color.white);
                _theme.ShadowText(new Rect(ix + iconSize * 2f + 26f, iy, 26f, iconSize), "=", _theme.Number, GuiTheme.Gold);
                _theme.Image(new Rect(ix + iconSize * 2f + 52f, iy - 4f, iconSize + 8f, iconSize + 8f), _art.Element(recipe.Result), Color.white);

                float tx = left + textX + 28f;
                float tw = panelWidth - textX - 56f;
                float ty = rowY + 10f;
                GUI.Label(new Rect(tx, ty, tw, 24f), $"<b>{recipe.Result.DisplayName}</b>", _theme.Title);
                ty += 26f;
                GUI.Label(new Rect(tx, ty, tw, 20f),
                    $"{recipe.Reagent.DisplayName} + {DisplayNames.Concept(recipe.Catalyst)}", _theme.Small);
                ty += 22f;

                IReadOnlyList<ElementEffect> effects = _session.ElementEffects.GetEffects(recipe.Result);

                if (effects.Count == 0)
                {
                    GUI.Label(new Rect(tx, ty, tw, 20f), "Sem efeito: serve de ingrediente.", _theme.Small);
                }

                foreach (ElementEffect effect in effects)
                {
                    var content = new GUIContent(effect.Description);
                    float h = _theme.Label.CalcHeight(content, tw);
                    GUI.Label(new Rect(tx, ty, tw, h), content, _theme.Label);
                    ty += h + 2f;
                }

                rowY += rowHeight;
            }

            GUI.EndScrollView();

            var close = new Rect(panel.xMax - 188f, panel.yMax - 62f, 160f, 42f);
            Vector2 mouse = Event.current != null ? Event.current.mousePosition : new Vector2(-1f, -1f);
            bool hover = close.Contains(mouse);
            _theme.ButtonSkin(close, ButtonTier.Primary, hover, 0.3f);
            _theme.ShadowText(close, "FECHAR", _theme.ButtonText, new Color(1f, 0.953f, 0.839f));
            GUI.Label(new Rect(panel.x + 28f, panel.yMax - 58f, 600f, 40f), "Conceitos puros (Carne, Fogo, Ferro...) não têm efeito próprio.", _theme.Small);

            if (GUI.Button(close, GUIContent.none, GUIStyle.none))
            {
                _showGrimoire = false;
            }
        }

        private float MeasureGrimoireRow(IAlchemyRecipe recipe, float textWidth)
        {
            float height = 10f + 26f + 22f;
            IReadOnlyList<ElementEffect> effects = _session.ElementEffects.GetEffects(recipe.Result);

            if (effects.Count == 0)
            {
                height += 22f;
            }

            foreach (ElementEffect effect in effects)
            {
                height += _theme.Label.CalcHeight(new GUIContent(effect.Description), textWidth) + 2f;
            }

            return Mathf.Max(92f, height + 14f);
        }

        private float DrawForecast(float x, float y, float w)
        {
            int turn = _session.Turns.TurnNumber;
            IReadOnlyList<RingRotation> shifts = _session.PlannedShifts(turn);
            IReadOnlyList<InvaderSpawnOrder> spawns = _session.InvasionPlanner.PlanSpawns(turn);

            if (shifts.Count == 0 && spawns.Count == 0)
            {
                GUI.Label(new Rect(x, y, w, LineHeight), "Nada previsto.", _theme.Small);
                return y + LineStep;
            }

            foreach (RingRotation shift in shifts)
            {
                int delta = shift.Steps * (int)shift.Direction;
                y = DrawWrappedLine(x, y, w, $"Giro: {DisplayNames.Ring(shift.Ring)}, {DisplayNames.Rotation(delta)}");
            }

            foreach (InvaderSpawnOrder spawn in spawns)
            {
                _theme.Image(new Rect(x, y - 3f, 28f, 28f), _art.Invader(spawn.Definition), ArtCatalog.InvaderTint(spawn.Definition.Id));
                y = DrawWrappedLine(x + 34f, y + 2f, w - 34f,
                    $"<color={GuiTheme.Hex(GuiTheme.Bad)}>{spawn.Count}x {spawn.Definition.DisplayName}</color> invade");
                y += 4f;
            }

            return y;
        }

        private float DrawWrappedLine(float x, float y, float w, string text)
        {
            var content = new GUIContent(text);
            float lineHeight = Mathf.Max(LineHeight, _theme.Label.CalcHeight(content, w));
            GUI.Label(new Rect(x, y, w, lineHeight), content, _theme.Label);
            return y + lineHeight + (LineStep - LineHeight);
        }

        private void DrawTurnBanner(float width)
        {
            float t = (Time.time - _bannerStart) / BannerDuration;

            if (t < 0f || t > 1f || _session.Turns.State == TurnState.GameOver || Hidden(SovereignOfAshes.Session.GameSettings.HideTurnBanner))
            {
                return;
            }

            float alpha = t < 0.15f ? t / 0.15f : t > 0.75f ? 1f - (t - 0.75f) / 0.25f : 1f;
            float y = 330f;
            float x = SidePanelWidth + 28f;
            float w = width - (SidePanelWidth + 28f) * 2f;
            var gold = new Color(GuiTheme.Gold.r, GuiTheme.Gold.g, GuiTheme.Gold.b, alpha);
            PartScope scope = BeginPart(SovereignOfAshes.Session.HudPart.TurnBanner, new Vector2(width * 0.5f, y + 55f));
            _theme.Fill(new Rect(x, y, w, 110f), new Color(0f, 0f, 0f, 0.6f * alpha));
            _theme.Fill(new Rect(x, y, w, 3f), gold);
            _theme.Fill(new Rect(x, y + 107f, w, 3f), gold);
            _theme.ShadowText(new Rect(x, y, w, 110f), $"TURNO {_session.Turns.TurnNumber}", _theme.Banner, gold);
            EndPart(scope);
        }

        private void DrawHand(float width, float height)
        {
            IReadOnlyList<ICardDefinition> hand = _session.Deck.Hand;
            bool canAct = _session.Player.CanAct && !IsAnimating;
            float handWidth = hand.Count * HandCardWidth + Mathf.Max(0, hand.Count - 1) * CardSpacing;
            float startX = (width - handWidth) * 0.5f;
            float baseY = height - HandCardHeight - 16f;
            Vector2 mouse = Event.current != null ? Event.current.mousePosition : new Vector2(-1f, -1f);

            _hoveredCard = -1;

            for (int i = 0; i < hand.Count; i++)
            {
                var slot = new Rect(startX + i * (HandCardWidth + CardSpacing), baseY - 24f, HandCardWidth, HandCardHeight + 24f);

                if (slot.Contains(mouse))
                {
                    _hoveredCard = i;
                }
            }

            if (_mobileUi)
            {
                // Sem mouse não existe "passar por cima": a prévia grande mostra a carta selecionada.
                _hoveredCard = _selectedCard;
            }

            DrawPiles(height);

            if (_forcedHoverCard >= 0 && _forcedHoverCard < hand.Count)
            {
                _hoveredCard = _forcedHoverCard; // só usado pela captura automática de telas
            }

            for (int i = 0; i < hand.Count; i++)
            {
                ICardDefinition card = hand[i];
                bool affordable = _session.Faith.CanAfford(card.Cost);
                bool usable = canAct && affordable;
                bool selected = i == _selectedCard;
                bool hovered = i == _hoveredCard;
                float lift = selected ? 26f : hovered && usable ? 16f : 0f;
                var rect = new Rect(startX + i * (HandCardWidth + CardSpacing), baseY - lift, HandCardWidth, HandCardHeight);

                Texture2D illustration = _art.CardIllustration(card);

                // A carta sempre é desenhada no layout nativo 178x240; no celular a matriz a reduz até o tamanho da mão.
                Matrix4x4 savedMatrix = GUI.matrix;
                Rect nativeRect = rect;

                if (HandCardScale != 1f)
                {
                    GUI.matrix = savedMatrix * Matrix4x4.TRS(new Vector3(rect.x, rect.y, 0f), Quaternion.identity, new Vector3(HandCardScale, HandCardScale, 1f));
                    nativeRect = new Rect(0f, 0f, CardWidth, CardHeight);
                }

                CardPainter.Draw(nativeRect, card, illustration != null ? illustration : _art.Card(card), _art.Sprite("crystal"), _theme, new CardVisualState
                {
                    Selected = selected,
                    Hovered = hovered,
                    Usable = usable,
                    Affordable = affordable,
                    Time = Time.time
                }, fillArtBox: illustration != null);

                GUI.matrix = savedMatrix;

                GUI.enabled = usable;

                if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
                {
                    OnCardClicked(i, card);
                }

                GUI.enabled = true;
            }

            // O botão principal tem tamanho próprio (Interface e controles); o ponto fixo é o canto da tela.
            PartScope endScope = BeginPart(SovereignOfAshes.Session.HudPart.EndTurn, new Vector2(width - 22f, height - 30f));
            Vector2 endMouse = Event.current != null ? Event.current.mousePosition : new Vector2(-1f, -1f);
            var endTurn = new Rect(width - 262f, height - 110f, 240f, 80f);
            bool endHover = endTurn.Contains(endMouse) && canAct;

            // Sem cartas que a Fé pague, o botão pulsa: é o convite para encerrar o turno (menos dúvida para quem começa).
            bool anyAffordable = false;

            for (int i = 0; i < hand.Count && !anyAffordable; i++)
            {
                anyAffordable = _session.Faith.CanAfford(hand[i].Cost);
            }

            bool nudge = canAct && !anyAffordable && _selectedCard < 0;
            if (canAct)
            {
                // Botão principal da partida; pulsa mais forte quando não há mais nada que a Fé pague.
                float pulse = nudge ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f) : 0.25f;
                _theme.ButtonSkin(endTurn, ButtonTier.Primary, endHover, pulse);
            }
            else
            {
                _theme.Frame(endTurn, new Color(0.25f, 0.22f, 0.2f), new Color(0.15f, 0.13f, 0.13f), 4f);
            }

            _theme.ShadowText(endTurn, "ENCERRAR\nTURNO", _theme.ButtonText, canAct ? new Color(1f, 0.953f, 0.839f) : GuiTheme.TextDim);

            GUI.enabled = canAct;

            if (GUI.Button(endTurn, GUIContent.none, GUIStyle.none))
            {
                _selectedCard = -1;
                _session.Player.EndTurn();
            }

            GUI.enabled = true;

            // Cancelar a seleção sem o botão direito do mouse (celular).
            if (_selectedCard >= 0)
            {
                var cancel = new Rect(width - 262f, height - 164f, 240f, 44f);
                _theme.ButtonSkin(cancel, ButtonTier.Secondary, cancel.Contains(endMouse));
                _theme.ShadowText(cancel, "CANCELAR CARTA", _theme.SmallNumber, cancel.Contains(endMouse) ? Color.white : GuiTheme.Parchment);

                if (GUI.Button(cancel, GUIContent.none, GUIStyle.none))
                {
                    _selectedCard = -1;
                }
            }

            EndPart(endScope);

            _zoomStartX = startX;
            _zoomBaseY = baseY;
            _zoomWidth = width;
        }

        private void OnCardClicked(int handIndex, ICardDefinition card)
        {
            if (card.IsGlobal())
            {
                if (_mobileUi && _selectedCard != handIndex)
                {
                    // No celular o primeiro toque só mostra a carta; o segundo toque joga (evita jogar sem ler).
                    _selectedCard = handIndex;
                    PlaySound(SoundId.CardSelect);
                    ShowHint("Toque de novo na carta para jogá-la.");
                    return;
                }

                CardPlayOutcome outcome = _session.Player.PlayFromHand(handIndex, null);
                ShowHint(PlayerActionService.Describe(outcome));
                _selectedCard = -1;
                return;
            }

            _selectedCard = _selectedCard == handIndex ? -1 : handIndex;

            if (_selectedCard >= 0)
            {
                PlaySound(SoundId.CardSelect);
                ShowHint(card.RequiresInvader
                    ? (_mobileUi ? "Toque num setor com invasor. CANCELAR CARTA desiste." : "Clique em um setor com invasor. Botão direito cancela.")
                    : (_mobileUi ? "Toque num setor destacado. CANCELAR CARTA desiste." : "Clique em um setor destacado. Botão direito cancela."));
            }
        }

        private void DrawHint(float width, float height)
        {
            if (Hidden(SovereignOfAshes.Session.GameSettings.HideHints))
            {
                return;
            }

            string text = Time.time < _hintUntil ? _hint : DefaultHint();

            if (!string.IsNullOrEmpty(text))
            {
                var line = new Rect(0f, height - HandCardHeight - 44f, width, 26f);
                PartScope scope = BeginPart(SovereignOfAshes.Session.HudPart.Hints, new Vector2(width * 0.5f, line.yMax));
                _theme.ShadowText(line, text, _theme.Centered, GuiTheme.Text);
                EndPart(scope);
            }
        }

        private string DefaultHint()
        {
            if (!_session.Player.CanAct)
            {
                return string.Empty;
            }

            return _selectedCard >= 0
                ? "Escolha o alvo no tabuleiro."
                : "Escolha uma carta. Cartas de uso imediato são jogadas ao clicar.";
        }

        private void ShowHint(string text)
        {
            _hint = text;
            _hintUntil = Time.time + 3f;
        }

        // ------------------------------------------------------------------ Tabuleiro: arte, dicas e cliques

        private void DrawBoardOverlay()
        {
            DrawPositionNumerals();

            // Núcleo Divino.
            Vector2 coreGui = WorldToGui(Vector2.zero);
            float pulse = 1f + 0.05f * Mathf.Sin(Time.time * 2.4f);
            float coreSize = 112f * pulse;
            _theme.Image(new Rect(coreGui.x - coreSize * 0.5f, coreGui.y - coreSize * 0.5f - 6f, coreSize, coreSize), _art.Sprite("core"), Color.white);
            _theme.ShadowText(new Rect(coreGui.x - 60f, coreGui.y + 46f, 120f, 30f), _session.DivineCore.CurrentHealth.ToString(),
                _theme.FloatText, Color.white);

            // Elementos da alquimia.
            foreach (TectonicSector sector in _session.Board.GetAllSectors())
            {
                if (sector.IsEmpty)
                {
                    continue;
                }

                Vector2 gui = WorldToGui(GetPlateCenter(sector));
                _theme.Image(new Rect(gui.x - 22f, gui.y - 22f, 44f, 44f), _art.Element(sector.Content.Definition), Color.white);
            }

            DrawIntentOverlay();

            // Invasores.
            foreach (InvaderEntity invader in _session.Invaders.Invaders)
            {
                if (!_invaderVisuals.TryGetValue(invader.Id, out InvaderVisual visual))
                {
                    continue;
                }

                Vector2 gui = WorldToGui(visual.Position);
                float bob = Mathf.Sin(Time.time * 3f + invader.Id) * 2f;
                bool hit = _invaderHitTime.TryGetValue(invader.Id, out float hitAt) && Time.time - hitAt < 0.25f;
                var spriteRect = new Rect(gui.x - 28f, gui.y - 38f + bob, 56f, 56f);

                _theme.Fill(new Rect(gui.x - 20f, gui.y + 14f, 40f, 5f), new Color(0f, 0f, 0f, 0.45f)); // sombra
                _theme.Image(spriteRect, _art.Invader(invader.Definition), hit ? new Color(1f, 0.45f, 0.45f) : ArtCatalog.InvaderTint(invader.Definition.Id));

                var bar = new Rect(gui.x - 24f, gui.y + 22f, 48f, 7f);
                _theme.DrawBar(bar, (float)invader.CurrentHealth / invader.MaxHealth, GuiTheme.Bad);
            }
        }

        private void DrawSectorTooltip()
        {
            if (_hovered == null || Event.current == null)
            {
                return;
            }

            _text.Clear();
            _text.Append("<b>").Append(DisplayNames.Ring(_hovered.Ring)).Append("</b>  ·  posição ")
                 .Append(_session.Board.GetPositionOf(_hovered));
            _text.Append('\n').Append(_hovered.IsEmpty ? "Setor vazio" : _hovered.Content.Definition.DisplayName);

            if (_hovered.Content is SectorElement element)
            {
                IReadOnlyList<ElementEffect> effects = _session.ElementEffects.GetEffects(element.Definition);

                foreach (ElementEffect effect in effects)
                {
                    _text.Append("\n<color=").Append(GuiTheme.Hex(GuiTheme.Gold)).Append('>').Append(effect.Description);

                    if (effect is BarrierEffect barrier)
                    {
                        int left = element.GetCounter(BarrierEffect.DurabilityCounter, barrier.MaxDurability);
                        _text.Append(" Restam ").Append(left).Append('.');
                    }

                    _text.Append("</color>");
                }

                if (effects.Count == 0)
                {
                    _text.Append("\n<color=").Append(GuiTheme.Hex(GuiTheme.TextDim)).Append(">Ingrediente: sem efeito próprio.</color>");
                }
            }

            InvaderEntity invader = _session.Invaders.GetInvaderAt(_hovered);

            if (invader != null)
            {
                _text.Append("\n<color=").Append(GuiTheme.Hex(GuiTheme.Bad)).Append(">")
                     .Append(invader.Name).Append(": ").Append(invader.CurrentHealth).Append('/').Append(invader.MaxHealth)
                     .Append(" HP, ataque ").Append(invader.Attack).Append("</color>");
            }

            AppendInfusionPreview(_hovered);

            Vector2 mouse = Event.current.mousePosition;
            var content = new GUIContent(_text.ToString());
            Texture2D portrait = invader != null ? _art.Painting(ArtCatalog.InvaderPortraitPath(invader.Definition.Id)) : null;
            float portraitHeight = portrait != null ? 104f : 0f;
            float contentHeight = _theme.Label.CalcHeight(content, 244f) + 22f;
            float panelHeight = contentHeight + portraitHeight;

            // Mantém o balão dentro da tela (perto das bordas ele sairia para fora).
            float screenWidth = Screen.width / _guiScale;
            float x = Mathf.Min(mouse.x + 20f, screenWidth - 272f - 8f);
            float y = Mathf.Min(mouse.y + 20f, CurrentHeight - panelHeight - 8f);
            var rect = new Rect(x, y, 272f, panelHeight);
            _theme.Panel(rect);

            if (portrait != null)
            {
                DrawPortrait(new Rect(rect.x + 14f, rect.y + 12f, 96f, 96f), portrait, null, GuiTheme.Bad);
            }

            GUI.Label(new Rect(rect.x + 14f, rect.y + 11f + portraitHeight, 244f, contentHeight - 22f), content, _theme.Label);
        }

        /// <summary>
        /// Com uma carta de infusão selecionada, diz o que ela faria neste setor. A ordem das receitas importa,
        /// e sem esta dica o jogador gastaria Fé em fusões que não acontecem.
        /// </summary>
        private void AppendInfusionPreview(TectonicSector sector)
        {
            if (_selectedCard < 0 || _selectedCard >= _session.Deck.Hand.Count)
            {
                return;
            }

            foreach (ITileEffect effect in _session.Deck.Hand[_selectedCard].Effects)
            {
                if (!(effect is ConceptInfusionEffect infusion))
                {
                    continue;
                }

                string concept = DisplayNames.Concept(infusion.Concept);

                if (_session.Alchemy.TryPreview(sector, infusion.Concept, out IElementDefinition result))
                {
                    string verb = sector.IsEmpty ? "Manifesta" : "Funde em";
                    _text.Append("\n<color=").Append(GuiTheme.Hex(GuiTheme.Good)).Append("><b>").Append(verb).Append(":</b> ")
                         .Append(result.DisplayName).Append("</color>");
                }
                else
                {
                    _text.Append("\n<color=").Append(GuiTheme.Hex(GuiTheme.Bad)).Append(">Sem reação: ").Append(concept)
                         .Append(" se perde aqui.</color>");
                }

                return;
            }
        }

        private void UpdateHover(float width, float height)
        {
            Event current = Event.current;

            if (current == null || current.type != EventType.Repaint)
            {
                return;
            }

            _hovered = IsOverBoardArea(current.mousePosition, width, height) && !IsAnimating
                ? PickSector(current.mousePosition)
                : null;
        }

        private void HandleBoardClick(float width, float height)
        {
            Event current = Event.current;

            if (current == null || current.type != EventType.MouseDown)
            {
                return;
            }

            if (current.button == 1)
            {
                _selectedCard = -1;
                current.Use();
                return;
            }

            if (current.button != 0 || _selectedCard < 0 || IsAnimating || !IsOverBoardArea(current.mousePosition, width, height))
            {
                return;
            }

            TectonicSector sector = PickSector(current.mousePosition);

            if (sector == null)
            {
                return;
            }

            CardPlayOutcome outcome = _session.Player.PlayFromHand(_selectedCard, sector);
            ShowHint(PlayerActionService.Describe(outcome));

            if (outcome == CardPlayOutcome.Played)
            {
                _selectedCard = -1;
            }

            current.Use();
        }

        private bool IsOverBoardArea(Vector2 guiPoint, float width, float height)
        {
            return guiPoint.x > 14f
                && guiPoint.x < width - 14f
                && guiPoint.y > TopBarHeight
                && guiPoint.y < height - HandAreaHeight + 20f
                && !IsOverPanel(guiPoint);
        }

        private TectonicSector PickSector(Vector2 guiPoint)
        {
            Vector3 world = GuiToWorld(guiPoint);
            return _layout.TryPick(world.x, world.y, out int ring, out int position)
                ? _session.Board.GetSectorAt((RingType)ring, position)
                : null;
        }

        // ------------------------------------------------------------------ Conversões e cores

        private Vector2 GetPlateCenter(TectonicSector sector)
        {
            int ring = (int)sector.Ring;
            float angle = _layout.GetAngleDegrees(sector.PlateIndex + _visualOffsets[ring]);
            BoardLayout.PolarToCartesian(_layout.GetCenterRadius(ring), angle, out float x, out float y);
            return new Vector2(x, y);
        }

        private Vector2 WorldToGui(Vector2 world)
        {
            Vector3 screen = _camera.WorldToScreenPoint(new Vector3(world.x, world.y, 0f));
            return new Vector2(screen.x / _guiScale, (Screen.height - screen.y) / _guiScale);
        }

        private Vector3 GuiToWorld(Vector2 gui)
        {
            var screen = new Vector3(gui.x * _guiScale, Screen.height - gui.y * _guiScale, -_camera.transform.position.z);
            return _camera.ScreenToWorldPoint(screen);
        }

        private static Color GetRingTint(RingType ring)
        {
            switch (ring)
            {
                case RingType.InnerSanctuary: return InnerRingTint;
                case RingType.MiddleCivilization: return MiddleRingTint;
                default: return OuterRingTint;
            }
        }

        private static Color GetToneColor(LogTone tone)
        {
            switch (tone)
            {
                case LogTone.Good: return GuiTheme.Good;
                case LogTone.Bad: return GuiTheme.Bad;
                case LogTone.Highlight: return GuiTheme.Gold;
                default: return GuiTheme.Text;
            }
        }
    }
}
