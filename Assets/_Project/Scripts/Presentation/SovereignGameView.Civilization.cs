using SovereignOfAshes.Presentation.Art;
using SovereignOfAshes.Session;
using UnityEngine;

namespace SovereignOfAshes.Presentation
{
    /// <summary>
    /// Parte "civilização" da view: a tela de escolha antes do pacto (4 seitas, cada uma com vantagem e preço).
    /// </summary>
    public sealed partial class SovereignGameView
    {
        private string _pendingCivilization = CivilizationCatalog.DefaultId;

        // Quão difícil é aprender cada civilização (para quem escolhe pela primeira vez).
        private static string CivilizationComplexity(string id)
        {
            switch (id)
            {
                case "ash_children": return "Fácil";
                case "abyss_smiths": return "Média";
                case "time_hermits": return "Média";
                default: return "Difícil";
            }
        }

        private void OpenCivilizationChoice(GameMode mode)
        {
            _pendingMode = mode;
            _uiScreen = UiScreen.Civilization;
        }

        private void DrawCivilizationChoice(float width, float height)
        {
            string modeName = _pendingMode == GameMode.Endless ? "Modo Infinito" : "Nova partida";
            float cardHeight = _mobileUi ? 580f : 520f; // no celular a fonte é maior: o cartão ganha altura
            float top = Mathf.Max(170f, (height - cardHeight) * 0.5f + 30f);
            float head = top - 150f;
            _theme.ShadowText(new Rect(0f, head, width, 56f), "ESCOLHA SUA CIVILIZAÇÃO", _theme.Heading, GuiTheme.Gold);
            _theme.Divider(width * 0.5f - 300f, head + 60f, 600f);
            _theme.ShadowText(new Rect(0f, head + 72f, width, 30f),
                $"{modeName}: cada seita muda como você joga. Primeira vez? Os Filhos da Cinza são a mais simples.", _theme.Centered, GuiTheme.Text);

            int count = CivilizationCatalog.All.Count;
            const float cardWidth = 340f;
            const float gap = 22f;
            float startX = (width - (count * cardWidth + (count - 1) * gap)) * 0.5f;
            Vector2 mouse = Event.current != null ? Event.current.mousePosition : new Vector2(-1f, -1f);

            for (int i = 0; i < count; i++)
            {
                CivilizationDefinition civilization = CivilizationCatalog.All[i];
                var rect = new Rect(startX + i * (cardWidth + gap), top, cardWidth, cardHeight);
                bool hover = rect.Contains(mouse);
                _theme.Frame(rect, hover ? GuiTheme.Gold : GuiTheme.Bronze,
                    hover ? GuiTheme.ChromeHover : GuiTheme.Ink, hover ? 5f : 4f);

                Texture2D portrait = CivilizationPortrait(civilization.Id, false);

                if (portrait != null)
                {
                    var portraitRect = new Rect(rect.x + 14f, rect.y + 14f, 84f, 84f);
                    _theme.Frame(portraitRect, GuiTheme.Bronze, Color.black, 2f);
                    CardPainter.DrawCover(new Rect(portraitRect.x + 2f, portraitRect.y + 2f, portraitRect.width - 4f, portraitRect.height - 4f), portrait);
                }

                GUI.Label(new Rect(rect.x + 108f, rect.y + 16f, rect.width - 120f, 56f), civilization.Name, _theme.Title);
                GUI.Label(new Rect(rect.x + 108f, rect.y + 70f, rect.width - 120f, 28f),
                    $"Poder {civilization.MilitaryPower}  ·  {CivilizationComplexity(civilization.Id)}", HintStyle);

                // Primeira partida: a civilização mais simples vem marcada como recomendada (as outras continuam livres).
                if (civilization.Id == CivilizationCatalog.DefaultId && _settings.GamesStarted == 0)
                {
                    var tag = new Rect(rect.xMax - 168f, rect.y - 15f, 156f, 28f);
                    _theme.Frame(tag, GuiTheme.Gold, GuiTheme.ChromeSelected, 2f);
                    _theme.ShadowText(tag, "RECOMENDADA", _theme.SmallNumber, Color.white);
                }

                var style = new GUIContent(civilization.Style);
                float styleHeight = HintStyle.CalcHeight(style, rect.width - 40f);
                GUI.Label(new Rect(rect.x + 20f, rect.y + 112f, rect.width - 40f, styleHeight), style, HintStyle);

                Color previous = GUI.color;
                float y = rect.y + 112f + styleHeight + 10f;

                var quote = new GUIContent("\u201C" + Story.CivilizationQuote(civilization.Id) + "\u201D");
                float quoteHeight = HintStyle.CalcHeight(quote, rect.width - 40f);
                GUI.color = GuiTheme.Gold;
                GUI.Label(new Rect(rect.x + 20f, y, rect.width - 40f, quoteHeight), quote, HintStyle);
                y += quoteHeight + 12f;

                GUI.color = Color.white;
                GUI.Label(new Rect(rect.x + 20f, y, rect.width - 40f, 22f), "VANTAGEM", _theme.Tag);
                var boon = new GUIContent(civilization.Boon);
                float boonHeight = HintStyle.CalcHeight(boon, rect.width - 40f);
                GUI.color = GuiTheme.Good;
                GUI.Label(new Rect(rect.x + 20f, y + 22f, rect.width - 40f, boonHeight), boon, HintStyle);
                y += 22f + boonHeight + 14f;

                GUI.color = Color.white;
                GUI.Label(new Rect(rect.x + 20f, y, rect.width - 40f, 22f), "PREÇO", _theme.Tag);
                var curse = new GUIContent(civilization.Curse);
                float curseHeight = HintStyle.CalcHeight(curse, rect.width - 40f);
                GUI.color = GuiTheme.Bad;
                GUI.Label(new Rect(rect.x + 20f, y + 22f, rect.width - 40f, curseHeight), curse, HintStyle);
                GUI.color = previous;

                GUI.color = GuiTheme.TextDim;
                GUI.Label(new Rect(rect.x + 20f, rect.yMax - 104f, rect.width - 40f, 22f), "OFERENDAS FAVORECEM", _theme.Tag);
                GUI.color = Color.white;
                GUI.Label(new Rect(rect.x + 20f, rect.yMax - 82f, rect.width - 40f, 26f), civilization.NicheLabel, _theme.Tag);
                GUI.color = previous;

                _theme.ShadowText(new Rect(rect.x, rect.yMax - 46f, rect.width, 30f), hover ? "CLIQUE PARA ESCOLHER" : "ESCOLHER",
                    _theme.Centered, hover ? GuiTheme.Gold : GuiTheme.TextDim);

                if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
                {
                    _pendingCivilization = civilization.Id;
                    OpenCovenantChoice(_pendingMode);
                    return;
                }
            }

            if (MenuButton(new Rect(width * 0.5f - 130f, top + cardHeight + 26f, 260f, 56f), "VOLTAR"))
            {
                _uiScreen = UiScreen.Menu;
            }
        }
    }
}
