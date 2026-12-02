using UnityEngine;

namespace SovereignOfAshes.Presentation
{
    /// <summary>
    /// Legenda dos anéis ao lado do tabuleiro: cada região aparece com a cara do seu terreno e uma frase curta
    /// ("de onde vêm os invasores", "onde vivem as civilizações"...). Some quando não há espaço ou nas dicas de texto ocultas.
    /// </summary>
    public sealed partial class SovereignGameView
    {
        // Do anel interno (0) ao externo (2).
        private static readonly string[] ZoneNames = { "SANTUÁRIO", "CIVILIZAÇÃO", "ERMOS" };
        private static readonly string[] ZoneRoles = { "último refúgio do Núcleo", "onde vivem as civilizações", "de onde vêm os invasores" };

        private void DrawRingLegend(float width)
        {
            if (_layout == null || _skin == null || TutorialActive || Hidden(SovereignOfAshes.Session.GameSettings.HideLegend))
            {
                return;
            }

            Vector2 center = WorldToGui(Vector2.zero);
            float radius = Mathf.Abs(WorldToGui(new Vector2(0f, _layout.OuterEdge)).y - center.y);
            const float HeaderHeight = 26f;
            const float RowHeight = 50f;
            const float LegendWidth = 222f;
            float height = HeaderHeight + RowHeight * 3f + 6f;
            var rect = new Rect(center.x + radius + 44f, center.y - height * 0.5f, LegendWidth, height);

            // O que importa é onde a legenda aparece na tela, já com o tamanho escolhido.
            var anchor = rect.position;
            Rect shown = ScaleAbout(anchor, PartScale(SovereignOfAshes.Session.HudPart.Legend), rect);

            // Sem espaço (tela estreita ou um painel por cima): a legenda não aparece.
            if (shown.xMax > width - 10f)
            {
                return;
            }

            for (int i = 0; i < _panelRects.Length; i++)
            {
                if (_panelRects[i].width > 0f && _panelRects[i].Overlaps(shown))
                {
                    return;
                }
            }

            PartScope scope = BeginPart(SovereignOfAshes.Session.HudPart.Legend, anchor);
            _theme.Fill(rect, new Color(0f, 0f, 0f, 0.40f));
            _theme.Fill(new Rect(rect.x, rect.y, rect.width, 2f), GuiTheme.Alpha(GuiTheme.Bronze, 0.8f));
            _theme.Fill(new Rect(rect.x, rect.yMax - 2f, rect.width, 2f), GuiTheme.Alpha(GuiTheme.Bronze, 0.8f));

            Color previous = GUI.color;
            GUI.color = GuiTheme.Tint(GuiTheme.TextDim);
            GUI.Label(new Rect(rect.x + 12f, rect.y + 5f, rect.width - 24f, 20f), "OS ANÉIS", _theme.Tag);
            GUI.color = previous;

            for (int row = 0; row < 3; row++)
            {
                int ring = 2 - row;
                float y = rect.y + HeaderHeight + row * RowHeight;
                var swatch = new Rect(rect.x + 12f, y + 9f, 30f, 30f);

                // Amostra do próprio terreno do anel.
                _theme.Fill(new Rect(swatch.x - 2f, swatch.y - 2f, swatch.width + 4f, swatch.height + 4f), new Color(0f, 0f, 0f, 0.9f));
                GUI.DrawTextureWithTexCoords(swatch, _skin.RingTextures[ring], new Rect(0.05f, 0.05f, 0.5f, 0.5f));
                _theme.Outline(swatch, GuiTheme.Alpha(GuiTheme.Gold, 0.7f), 1f);

                GUI.color = GuiTheme.Tint(Color.white);
                GUI.Label(new Rect(rect.x + 54f, y + 7f, rect.width - 60f, 20f), ZoneNames[ring], _theme.Tag);
                GUI.color = GuiTheme.Tint(GuiTheme.TextDim);
                GUI.Label(new Rect(rect.x + 54f, y + 26f, rect.width - 60f, 20f), ZoneRoles[ring], _theme.Small);
                GUI.color = previous;
            }

            EndPart(scope);
        }
    }
}
