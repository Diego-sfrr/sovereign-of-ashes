using System;
using System.Collections.Generic;
using SovereignOfAshes.Session;
using UnityEngine;

namespace SovereignOfAshes.Presentation
{
    /// <summary>
    /// Parte "Pactos" da view: antes de começar a partida o jogador escolhe 1 de 3 pactos sorteados
    /// (ou segue sem pacto). O efeito do pacto é aplicado pelo <see cref="CovenantCatalog"/> na configuração.
    /// </summary>
    public sealed partial class SovereignGameView
    {
        private GameMode _pendingMode = GameMode.Standard;
        private IReadOnlyList<Covenant> _covenantChoices = new List<Covenant>();

        private void OpenCovenantChoice(GameMode mode)
        {
            _pendingMode = mode;

            // Com semente fixa as opções são sempre as mesmas, para a mesma partida poder ser repetida.
            var random = _settings.Seed != 0 ? new System.Random(_settings.Seed) : new System.Random();
            _covenantChoices = CovenantCatalog.PickThree(random);
            _uiScreen = UiScreen.Covenant;
        }

        private void DrawCovenantChoice(float width, float height)
        {
            string modeName = _pendingMode == GameMode.Endless ? "Modo Infinito" : "Nova partida";
            float head = Mathf.Max(170f, (height - 360f) * 0.5f + 30f) - 150f;
            _theme.ShadowText(new Rect(0f, head, width, 56f), "ESCOLHA UM PACTO", _theme.Heading, GuiTheme.Gold);
            _theme.Divider(width * 0.5f - 280f, head + 60f, 560f);
            _theme.ShadowText(new Rect(0f, head + 72f, width, 30f),
                $"{modeName} com {CivilizationCatalog.Find(_pendingCivilization)?.Name ?? "os Filhos da Cinza"}: um pacto muda as regras desta partida. Primeira vez? Toque em JOGAR SEM PACTO.", _theme.Centered, GuiTheme.Text);

            const float cardWidth = 360f;
            const float cardHeight = 360f;
            const float gap = 36f;
            int count = _covenantChoices.Count;
            float startX = (width - (count * cardWidth + (count - 1) * gap)) * 0.5f;
            float top = Mathf.Max(170f, (height - cardHeight) * 0.5f + 30f);
            Vector2 mouse = Event.current != null ? Event.current.mousePosition : new Vector2(-1f, -1f);

            for (int i = 0; i < count; i++)
            {
                Covenant covenant = _covenantChoices[i];
                var rect = new Rect(startX + i * (cardWidth + gap), top, cardWidth, cardHeight);
                bool hover = rect.Contains(mouse);
                _theme.Frame(rect, hover ? GuiTheme.Gold : GuiTheme.Bronze,
                    hover ? GuiTheme.ChromeHover : GuiTheme.Ink, hover ? 5f : 4f);

                _theme.ShadowText(new Rect(rect.x + 10f, rect.y + 24f, rect.width - 20f, 48f), covenant.Name, _theme.Heading, GuiTheme.Gold);
                _theme.Divider(rect.x + 30f, rect.y + 82f, rect.width - 60f);

                GUI.Label(new Rect(rect.x + 28f, rect.y + 104f, rect.width - 56f, 24f), "VANTAGEM", _theme.Tag);
                var boon = new GUIContent(covenant.Boon);
                float boonHeight = BodyStyle.CalcHeight(boon, rect.width - 56f);
                Color previous = GUI.color;
                GUI.color = GuiTheme.Good;
                GUI.Label(new Rect(rect.x + 28f, rect.y + 130f, rect.width - 56f, boonHeight), boon, BodyStyle);

                GUI.color = Color.white;
                float curseTop = rect.y + 130f + boonHeight + 22f;
                GUI.Label(new Rect(rect.x + 28f, curseTop, rect.width - 56f, 24f), "PREÇO", _theme.Tag);
                var curse = new GUIContent(covenant.Curse);
                float curseHeight = BodyStyle.CalcHeight(curse, rect.width - 56f);
                GUI.color = GuiTheme.Bad;
                GUI.Label(new Rect(rect.x + 28f, curseTop + 26f, rect.width - 56f, curseHeight), curse, BodyStyle);
                GUI.color = previous;

                _theme.ShadowText(new Rect(rect.x, rect.yMax - 52f, rect.width, 36f), hover ? "CLIQUE PARA ESCOLHER" : "ESCOLHER",
                    _theme.Centered, hover ? GuiTheme.Gold : GuiTheme.TextDim);

                if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
                {
                    StartGame(_pendingMode, covenant.Id, _pendingCivilization);
                    return;
                }
            }

            float below = top + cardHeight + 28f;

            // Primeira partida: sem pacto é o caminho mais simples, então o botão ganha o destaque.
            if (MenuButton(new Rect(width * 0.5f - 330f, below, 320f, 56f), "JOGAR SEM PACTO", primary: _settings.GamesStarted <= 1))
            {
                StartGame(_pendingMode, null, _pendingCivilization);
            }

            if (MenuButton(new Rect(width * 0.5f + 10f, below, 320f, 56f), "VOLTAR"))
            {
                _uiScreen = UiScreen.Civilization;
            }
        }
    }
}
