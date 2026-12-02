using SovereignOfAshes.Cards;
using SovereignOfAshes.Session;
using SovereignOfAshes.Turns;
using UnityEngine;

namespace SovereignOfAshes.Presentation
{
    /// <summary>
    /// Tutorial guiado e curto: uma partida fácil e sempre igual (semente fixa) com um painel de uma instrução por vez.
    /// Princípios: uma tarefa por passo, frases curtas, destaque do que deve ser tocado, avanço automático quando o
    /// jogador faz a ação (aprender fazendo) e tela limpa (só o essencial aparece durante o tutorial).
    /// </summary>
    public sealed partial class SovereignGameView
    {
        private const int TutorialSeed = 7;

        private enum TutorialArea
        {
            None,
            Board,
            TopBar,
            Hand,
            TargetCard,
            EndTurn
        }

        private enum TutorialAdvance
        {
            Button,
            SelectCard,
            PlayCard,
            EndTurn
        }

        private struct TutorialStep
        {
            public string Title;
            public string Body;
            public TutorialArea Area;
            public TutorialAdvance Advance;
        }

        private static readonly TutorialStep[] TutorialSteps =
        {
            // Começa já com uma ação (aprender fazendo): nada de telas só de leitura antes de tocar em algo.
            new TutorialStep
            {
                Title = "Toque na carta que brilha",
                Body = "Seu objetivo é proteger o Núcleo, o círculo no centro. Para começar, toque na carta que está brilhando lá embaixo.",
                Area = TutorialArea.TargetCard,
                Advance = TutorialAdvance.SelectCard
            },
            new TutorialStep
            {
                Title = "Agora toque num setor",
                Body = "Toque num pedaço dos círculos para usar a carta ali. Ela gasta Fé: são os cristais azuis lá em cima.",
                Area = TutorialArea.Board,
                Advance = TutorialAdvance.PlayCard
            },
            new TutorialStep
            {
                Title = "Encerre o turno",
                Body = "Muito bem! Quando não tiver mais o que jogar, toque em ENCERRAR TURNO. Aí os invasores andam.",
                Area = TutorialArea.EndTurn,
                Advance = TutorialAdvance.EndTurn
            },
            new TutorialStep
            {
                Title = "Os invasores",
                Body = "Eles vêm dos Ermos (o anel de fora, de terra rachada) e andam rumo ao Núcleo. As setas mostram para onde cada um vai. Cartas de ataque (como Lança de Fogo) derrubam eles antes que cheguem lá.",
                Area = TutorialArea.Board
            },
            new TutorialStep
            {
                Title = "Alquimia",
                Body = "Cartas Infundir colocam um conceito (Ferro, Fogo...) num setor. Jogue outro por cima para criar algo novo. A tecla G abre o Grimório com as receitas.",
                Area = TutorialArea.Hand
            },
            new TutorialStep
            {
                Title = "Pronto!",
                Body = "Agora é com você. Em JOGAR AGORA você escolhe uma civilização (Filhos da Cinza é a mais simples) e começa. Quer ver mais coisas na tela? Use o botão MAIS INFO.",
                Area = TutorialArea.None
            }
        };

        private int _tutorialStep = -1;
        private bool _startingTutorial;
        private int _tutorialStartTurn;
        private int _tutorialStartHand;

        private bool TutorialActive => _tutorialStep >= 0 && _tutorialStep < TutorialSteps.Length && _session != null;

        private void StartTutorial()
        {
            GameSettings next = _settings.Clone();
            next.Mode = GameMode.Standard;
            next.Difficulty = Difficulty.Easy;
            next.Seed = TutorialSeed;
            next.CovenantId = null;
            next.CivilizationId = null;
            _startingTutorial = true;
            _bootstrapper.StartNewGame(next);
        }

        // Usados só pelo modo de captura automática de telas.
        internal void StartTutorialForCapture() => StartTutorial();

        internal void SetTutorialStepForCapture(int step)
        {
            _tutorialStep = step;
            EnterTutorialStep();
        }

        // Chamado quando uma partida é criada: só a iniciada pelo botão TUTORIAL fica guiada.
        private void ResetTutorialForNewSession()
        {
            _tutorialStep = _startingTutorial ? 0 : -1;
            _startingTutorial = false;
            EnterTutorialStep();
        }

        private void EndTutorial(bool completed)
        {
            _tutorialStep = -1;

            if (completed && !_settings.TutorialDone)
            {
                _settings.TutorialDone = true;
                SaveSettings();
            }
        }

        private void EnterTutorialStep()
        {
            if (_session == null)
            {
                return;
            }

            _tutorialStartTurn = _session.Turns.TurnNumber;
            _tutorialStartHand = _session.Deck.Hand.Count;
        }

        private void NextTutorialStep()
        {
            _tutorialStep++;

            if (_tutorialStep >= TutorialSteps.Length)
            {
                EndTutorial(completed: true);
                return;
            }

            EnterTutorialStep();
        }

        // Primeira carta que precisa de alvo no tabuleiro (a que o tutorial pede para tocar).
        private int TutorialTargetCardIndex()
        {
            var hand = _session.Deck.Hand;

            for (int i = 0; i < hand.Count; i++)
            {
                if (!hand[i].IsGlobal())
                {
                    return i;
                }
            }

            return -1;
        }

        private Rect TutorialAreaRect(TutorialArea area, float width, float height)
        {
            switch (area)
            {
                case TutorialArea.TopBar:
                    return new Rect(4f, 2f, width - 8f, TopBarHeight);
                case TutorialArea.Hand:
                    return new Rect((width - 1040f) * 0.5f, height - HandCardHeight - 40f, 1040f, HandCardHeight + 36f);
                case TutorialArea.TargetCard:
                {
                    int index = TutorialTargetCardIndex();
                    int count = _session.Deck.Hand.Count;

                    if (index < 0 || count == 0)
                    {
                        return TutorialAreaRect(TutorialArea.Hand, width, height);
                    }

                    float handWidth = count * HandCardWidth + (count - 1) * CardSpacing;
                    float startX = (width - handWidth) * 0.5f;
                    return Grow(new Rect(startX + index * (HandCardWidth + CardSpacing), height - HandCardHeight - 16f, HandCardWidth, HandCardHeight), 8f);
                }

                case TutorialArea.EndTurn:
                    return new Rect(width - 270f, height - 118f, 256f, 96f);
                case TutorialArea.Board:
                    return new Rect(width * 0.5f - 400f, TopBarHeight + 18f, 800f, height - TopBarHeight - HandAreaHeight - 30f);
                default:
                    return Rect.zero;
            }
        }

        private static Rect Grow(Rect rect, float by) => new Rect(rect.x - by, rect.y - by, rect.width + by * 2f, rect.height + by * 2f);

        private void DrawTutorial(float width, float height)
        {
            if (!TutorialActive || _uiScreen != UiScreen.Playing || _session.Turns.State == TurnState.GameOver)
            {
                return;
            }

            TutorialStep step = TutorialSteps[_tutorialStep];
            int handNow = _session.Deck.Hand.Count;

            // Os passos de ação avançam sozinhos quando o jogador faz o pedido.
            if (step.Advance == TutorialAdvance.SelectCard)
            {
                if (handNow < _tutorialStartHand)
                {
                    NextTutorialStep(); // jogou uma carta de uso imediato: pula também o passo do alvo
                    NextTutorialStep();
                    return;
                }

                if (_selectedCard >= 0)
                {
                    NextTutorialStep();
                    return;
                }
            }
            else if (step.Advance == TutorialAdvance.PlayCard)
            {
                if (handNow < _tutorialStartHand)
                {
                    NextTutorialStep();
                    return;
                }

                if (_selectedCard < 0)
                {
                    _tutorialStep--; // desistiu da carta: volta a pedir para escolher
                    EnterTutorialStep();
                    return;
                }
            }
            else if (step.Advance == TutorialAdvance.EndTurn && _session.Turns.TurnNumber > _tutorialStartTurn)
            {
                NextTutorialStep();
                return;
            }

            Rect highlight = TutorialAreaRect(step.Area, width, height);

            if (highlight.width > 0f)
            {
                float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 4f);
                Color gold = new Color(GuiTheme.Gold.r, GuiTheme.Gold.g, GuiTheme.Gold.b, pulse);
                _theme.Outline(highlight, gold, 5f);
            }

            // Painel de instruções no alto da tela, sem cobrir a mão.
            const float panelWidth = 760f;
            var content = new GUIContent(step.Body);
            float bodyHeight = BodyStyle.CalcHeight(content, panelWidth - 60f);
            float panelHeight = 58f + bodyHeight + 78f;
            var panel = new Rect((width - panelWidth) * 0.5f, TopBarHeight + 14f, panelWidth, panelHeight);
            _theme.Panel(panel);

            _theme.ShadowText(new Rect(panel.x + 30f, panel.y + 12f, panel.width - 200f, 34f), step.Title, _theme.Title, GuiTheme.Gold);
            _theme.ShadowText(new Rect(panel.xMax - 190f, panel.y + 12f, 160f, 34f),
                $"Passo {_tutorialStep + 1} de {TutorialSteps.Length}", _theme.Small, GuiTheme.TextDim);
            GUI.Label(new Rect(panel.x + 30f, panel.y + 52f, panel.width - 60f, bodyHeight), content, BodyStyle);

            float buttonsY = panel.yMax - 62f;
            bool lastStep = _tutorialStep == TutorialSteps.Length - 1;

            if (lastStep)
            {
                if (MenuButton(new Rect(panel.x + 30f, buttonsY, 400f, 46f), "COMEÇAR PARTIDA DE VERDADE", primary: true))
                {
                    EndTutorial(completed: true);
                    _bootstrapper.CloseSession();
                    OpenCivilizationChoice(GameMode.Standard);
                    return;
                }

                if (MenuButton(new Rect(panel.xMax - 320f, buttonsY, 290f, 46f), "CONTINUAR TREINANDO"))
                {
                    NextTutorialStep();
                }

                return;
            }

            if (step.Advance == TutorialAdvance.Button)
            {
                if (MenuButton(new Rect(panel.xMax - 250f, buttonsY, 220f, 46f), "PRÓXIMO", primary: true))
                {
                    NextTutorialStep();
                }
            }
            else if (MenuButton(new Rect(panel.xMax - 250f, buttonsY, 220f, 46f), "PULAR PASSO"))
            {
                NextTutorialStep();
            }

            if (MenuButton(new Rect(panel.x + 30f, buttonsY, 260f, 46f), "PULAR TUTORIAL"))
            {
                EndTutorial(completed: true);
            }
        }
    }
}
