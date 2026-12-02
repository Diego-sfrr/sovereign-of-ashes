using UnityEngine;

namespace SovereignOfAshes.Presentation
{
    /// <summary>
    /// Painéis do HUD que mudam de lugar: Civilizações (esquerda), Crônica (direita) e Intervenção. Cada um tem uma
    /// barrinha de arrastar no alto (mouse ou dedo); toque duplo na barrinha devolve o painel ao lugar padrão.
    /// A posição fica salva nas preferências.
    /// </summary>
    public sealed partial class SovereignGameView
    {
        private const int PanelIdLeft = 0;
        private const int PanelIdRight = 1;
        private const int PanelIdRing = 2;

        private readonly Rect[] _panelRects = new Rect[SovereignOfAshes.Session.GameSettings.MovablePanels];
        private int _draggingPanel = -1;
        private Vector2 _dragGrab;
        private bool _panelsLocked;

        private float HandleHeight => _mobileUi ? 24f : 16f;

        /// <summary>Se o jogador ocultou este elemento do HUD (durante o tutorial tudo aparece).</summary>
        private bool Hidden(int bit) => ((TutorialActive ? TutorialHud : _settings.HiddenElements) & bit) != 0;

        // No tutorial a tela fica ainda mais limpa: sem Intervenção.
        private const int TutorialHud = SovereignOfAshes.Session.GameSettings.SimpleHud | SovereignOfAshes.Session.GameSettings.HideIntervention;

        /// <summary>Se a tela está no modo simples (o padrão): a Intervenção só aparece a partir do turno 2 e recolhida.</summary>
        private bool IsSimpleHud =>
            (_settings.HiddenElements & SovereignOfAshes.Session.GameSettings.ClassicHideMask) == SovereignOfAshes.Session.GameSettings.SimpleHud;

        // Usado só pelo modo de captura automática de telas.
        internal void MovePanelForCapture(int id, int x, int y) => _settings.SetPanelOffset(id, x, y);

        /// <summary>
        /// Posição final do painel: a padrão mais o deslocamento salvo, sem sair da tela. O retorno está nas medidas
        /// normais (o painel é desenhado dentro de <c>BeginPart</c>, que aplica o tamanho escolhido em torno de <paramref name="anchor"/>);
        /// <c>_panelRects</c> guarda onde ele realmente aparece, já com o tamanho aplicado.
        /// </summary>
        private Rect PlacePanel(int id, Rect basis, float width, float height, SovereignOfAshes.Session.HudPart part, Vector2 anchor)
        {
            (int x, int y) = _settings.GetPanelOffset(id);
            var rect = new Rect(basis.x + x, basis.y + y, basis.width, basis.height);
            float scale = Mathf.Max(0.1f, PartScale(part));

            // Mantém o painel (e a barrinha) sempre ao alcance do dedo, olhando o tamanho que ele tem na tela.
            Rect screen = ScaleAbout(anchor, scale, rect);
            float minY = TopBarHeight + HandleHeight * scale + 2f;
            screen.x = Mathf.Clamp(screen.x, 4f, Mathf.Max(4f, width - screen.width - 4f));
            screen.y = Mathf.Clamp(screen.y, minY, Mathf.Max(minY, height - 90f));
            rect.x = anchor.x + (screen.x - anchor.x) / scale;
            rect.y = anchor.y + (screen.y - anchor.y) / scale;
            _panelRects[id] = screen;
            return rect;
        }

        /// <summary>Barrinha de arrastar acima do painel.</summary>
        private void DrawPanelHandle(int id, Rect basis, Rect panel)
        {
            var handle = new Rect(panel.x, panel.y - HandleHeight, panel.width, HandleHeight - 2f);
            Event current = Event.current;
            int control = GUIUtility.GetControlID(FocusType.Passive);
            bool hover = handle.Contains(current != null ? current.mousePosition : new Vector2(-1f, -1f));
            bool dragging = _draggingPanel == id;

            _theme.Fill(handle, dragging ? GuiTheme.Alpha(GuiTheme.ChromeSelected, 0.95f)
                : hover ? GuiTheme.Alpha(GuiTheme.ChromeHover, 0.92f) : GuiTheme.Alpha(GuiTheme.Chrome, 0.82f));
            _theme.Outline(handle, dragging || hover ? GuiTheme.Gold : GuiTheme.Bronze, 1f);

            // Três pontinhos no meio: indica que dá para arrastar.
            for (int i = -1; i <= 1; i++)
            {
                _theme.Fill(new Rect(handle.center.x + i * 10f - 2f, handle.center.y - 2f, 4f, 4f), dragging || hover ? GuiTheme.Gold : GuiTheme.TextDim);
            }

            if (current == null || _panelsLocked)
            {
                return;
            }

            switch (current.GetTypeForControl(control))
            {
                case EventType.MouseDown:
                    if (current.button == 0 && handle.Contains(current.mousePosition))
                    {
                        if (current.clickCount >= 2)
                        {
                            // Toque duplo: volta ao lugar padrão.
                            _settings.SetPanelOffset(id, 0, 0);
                            SaveSettings();
                        }
                        else
                        {
                            _draggingPanel = id;
                            _dragGrab = current.mousePosition - new Vector2(panel.x, panel.y);
                            GUIUtility.hotControl = control;
                        }

                        current.Use();
                    }

                    break;
                case EventType.MouseDrag:
                    if (_draggingPanel == id && GUIUtility.hotControl == control)
                    {
                        Vector2 target = current.mousePosition - _dragGrab;
                        _settings.SetPanelOffset(id, Mathf.RoundToInt(target.x - basis.x), Mathf.RoundToInt(target.y - basis.y));
                        current.Use();
                    }

                    break;
                case EventType.MouseUp:
                    if (_draggingPanel == id && GUIUtility.hotControl == control)
                    {
                        GUIUtility.hotControl = 0;
                        _draggingPanel = -1;
                        SaveSettings();
                        current.Use();
                    }

                    break;
            }
        }

        /// <summary>Se o ponto está sobre algum painel (o clique não deve cair no tabuleiro por baixo).</summary>
        private bool IsOverPanel(Vector2 point)
        {
            if (_tipRect.width > 0f && _tipRect.Contains(point))
            {
                return true;
            }

            for (int i = 0; i < _panelRects.Length; i++)
            {
                Rect rect = _panelRects[i];
                float handle = HandleHeight * PartScale(PanelPart(i));

                if (rect.width > 0f && new Rect(rect.x, rect.y - handle, rect.width, rect.height + handle).Contains(point))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
