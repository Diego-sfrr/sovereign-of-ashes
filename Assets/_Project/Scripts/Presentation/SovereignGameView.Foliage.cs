using UnityEngine;

namespace SovereignOfAshes.Presentation
{
    /// <summary>
    /// Folhagem decorativa (vinhas penduradas, moitas, folhas em volta do tabuleiro) e a troca de cores na hora.
    /// Tudo é gerado por código em <see cref="FoliageSet"/> e pode ser ligado ou desligado em Configurações &gt; Interface.
    /// </summary>
    public sealed partial class SovereignGameView
    {
        // Pedido de troca de paleta, aplicado no começo do próximo desenho (não no meio de um).
        private int _pendingColorTheme = -1;

        private void ApplyColorThemeNow(int theme)
        {
            GuiTheme.SetPalette(theme == 1 ? PaletteKind.Ember : PaletteKind.Emerald);

            // O tema (estilos e texturas) e os estilos derivados dele são refeitos com as cores novas.
            _theme?.Dispose();
            _theme = null;
            _bodyStyle = null;
            _hintStyle = null;
            _epilogueStyle = null;
            _longTextStyle = null;
            _progressStyle = null;
            _statusBadStyle = null;

            // O tabuleiro (terreno dos anéis e fundo) também usa a paleta.
            _skin = CreateSkin(_art);

            if (_session != null && _layout != null && _board != null)
            {
                _board.Dispose();
                _board = new BoardRenderer(_layout, transform, _skin);
                _board.SetBackdropTint(GuiTheme.BoardBackdropTint);
            }
        }

        private bool FoliageVisible => GuiTheme.FoliageEnabled && _theme != null && _theme.Foliage != null;

        /// <summary>Vinhas penduradas nos cantos de cima e moitas nos cantos de baixo, atrás dos menus.</summary>
        private void DrawMenuFoliage(float width, float height)
        {
            if (!FoliageVisible)
            {
                return;
            }

            FoliageSet foliage = _theme.Foliage;
            float scale = 3f * Mathf.Clamp(height / 1080f, 0.8f, 1f);
            float vineWidth = 36f * scale;
            float[] offsets = { -14f, 46f, 108f, 170f };
            float[] drops = { -10f, -26f, -6f, -34f };

            for (int i = 0; i < offsets.Length; i++)
            {
                foliage.DrawVine(i, offsets[i], drops[i], scale, i * 1.7f, 0.95f);
                foliage.DrawVine(i + 1, width - offsets[i] - vineWidth, drops[i] - 4f, scale, i * 1.3f + 2f, 0.95f);
            }

            // No menu principal as moitas são desenhadas depois da vinheta escura (DrawMenuBushes); nas outras telas, já aqui.
            if (_uiScreen != UiScreen.Menu)
            {
                DrawMenuBushes(width, height);
            }
        }

        private void DrawMenuBushes(float width, float height)
        {
            if (!FoliageVisible)
            {
                return;
            }

            FoliageSet foliage = _theme.Foliage;
            float fit = Mathf.Clamp(height / 1080f, 0.8f, 1f);
            float bushWidth = 96f * 2.8f * fit;
            float bushHeight = 56f * 2.8f * fit;
            foliage.DrawBush(new Rect(-12f, height - bushHeight + 8f, bushWidth, bushHeight), 0, false, 1f);
            foliage.DrawBush(new Rect(width - bushWidth + 12f, height - bushHeight + 8f, bushWidth, bushHeight), 1, true, 1f);
        }

        /// <summary>Vinhas curtas penduradas na barra superior durante a partida.</summary>
        private void DrawGameFoliage(float width)
        {
            if (!FoliageVisible)
            {
                return;
            }

            FoliageSet foliage = _theme.Foliage;
            float scale = 2.3f;
            float top = TopBarHeight - 4f;
            float[] xs = { 0.04f, 0.13f, 0.30f, 0.74f, 0.83f, 0.91f, 0.97f };

            for (int i = 0; i < xs.Length; i++)
            {
                foliage.DrawVine(i, width * xs[i], top, scale, i * 1.9f, 0.92f);
            }
        }
    }
}
