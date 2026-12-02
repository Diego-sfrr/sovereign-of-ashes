using System;
using System.Collections;
using System.IO;
using SovereignOfAshes.Board;
using SovereignOfAshes.Cards;
using SovereignOfAshes.Core;
using SovereignOfAshes.Session;
using SovereignOfAshes.Turns;
using UnityEngine;

namespace SovereignOfAshes.Presentation
{
    /// <summary>
    /// Modo de captura automática para conferir a interface sem interação humana.
    /// Ativado pela linha de comando: <c>SovereignOfAshes.exe -sovereign-capture "C:\pasta"</c>.
    /// Joga alguns turnos sozinho (pela mesma API do jogador), salva prints em PNG e fecha o jogo.
    /// Não usa mouse nem teclado do sistema.
    /// </summary>
    public sealed class SovereignCaptureHarness : MonoBehaviour
    {
        /// <summary>Argumento de linha de comando que ativa o modo.</summary>
        public const string Argument = "-sovereign-capture";

        private const int MaxTurns = 8;

        private string _directory;
        private SovereignGameView _view;

        /// <summary>
        /// Adiciona o modo de captura ao objeto se o argumento estiver presente.
        /// </summary>
        /// <param name="host">Objeto que tem o <see cref="SovereignGameView"/>.</param>
        public static void AttachIfRequested(GameObject host)
        {
            string directory = ReadDirectory(Environment.GetCommandLineArgs());

            if (host == null || directory == null)
            {
                return;
            }

            var harness = host.AddComponent<SovereignCaptureHarness>();
            harness._directory = directory;
            harness._view = host.GetComponent<SovereignGameView>();
        }

        /// <summary>
        /// Lê a pasta de saída dos argumentos (o valor logo após <see cref="Argument"/>).
        /// </summary>
        /// <param name="args">Argumentos da linha de comando.</param>
        /// <returns>A pasta, ou <c>null</c> se o modo não foi pedido.</returns>
        public static string ReadDirectory(string[] args)
        {
            if (args == null)
            {
                return null;
            }

            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], Argument, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(args[i + 1]))
                {
                    return args[i + 1];
                }
            }

            return null;
        }

        private void Start()
        {
            Directory.CreateDirectory(_directory);
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            yield return new WaitForSeconds(2.5f);

            // Menus (a partida só começa depois, como para o jogador).
            yield return Capture("m1-menu-principal");
            _view.ShowScreenForCapture("settings");
            yield return new WaitForSeconds(0.4f);
            yield return Capture("m2-configuracoes");
            _view.ShowScreenForCapture("howto");
            yield return new WaitForSeconds(0.4f);
            yield return Capture("m3-como-jogar");
            _view.ShowScreenForCapture("civilization");
            yield return new WaitForSeconds(0.4f);
            yield return Capture("m8-civilizacoes");
            _view.ShowScreenForCapture("covenant");
            yield return new WaitForSeconds(0.4f);
            yield return Capture("m7-pactos");
            _view.ShowScreenForCapture("achievements");
            yield return new WaitForSeconds(0.4f);
            yield return Capture("m5-conquistas");
            _view.ShowScreenForCapture("support");
            yield return new WaitForSeconds(0.4f);
            yield return Capture("m8-apoio");
            _view.ShowScreenForCapture("interface");
            yield return new WaitForSeconds(0.4f);
            yield return Capture("m11-interface");
            _view.ApplyPartDemoForCapture(true);
            _view.ShowScreenForCapture("parts");
            yield return new WaitForSeconds(0.4f);
            yield return Capture("m13-elementos");
            _view.ApplyPartDemoForCapture(false);
            _view.ShowScreenForCapture("feedback");
            yield return new WaitForSeconds(0.4f);
            yield return Capture("m9-feedback");

            // Faixa de atualização em cada etapa (nada é baixado: só o desenho da faixa).
            foreach (string state in new[] { "idle", "downloading", "ready", "failed", "permission" })
            {
                _view.ShowUpdateForCapture(state);
                yield return new WaitForSeconds(0.4f);
                yield return Capture("m15-atualizacao-" + state);
            }

            _view.ClearUpdateForCapture();
            _view.ShowScreenForCapture("menu");

            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-sovereign-tutorial") >= 0)
            {
                _view.StartTutorialForCapture();
                yield return new WaitForSeconds(2.5f);

                foreach (int step in new[] { 0, 1, 2, 3, 4, 5, 6 })
                {
                    _view.SetTutorialStepForCapture(step);
                    yield return new WaitForSeconds(0.5f);
                    yield return Capture($"t{step + 1}-tutorial");
                }

                Application.Quit();
                yield break;
            }

            _view.StartGameForCapture(Array.IndexOf(Environment.GetCommandLineArgs(), "-sovereign-endless") >= 0);
            yield return new WaitForSeconds(2.5f);

            _view.SetPausedForCapture(true);
            yield return new WaitForSeconds(0.4f);
            yield return Capture("m4-pausa");
            _view.SetPausedForCapture(false);
            yield return new WaitForSeconds(0.3f);

            yield return Capture("01-inicio");

            // Dica guiada (aparece uma única vez, no momento em que a mecânica surge).
            _view.ForceTipForCapture(1);
            yield return new WaitForSeconds(0.4f);
            yield return Capture("m12-dica-guiada");
            _view.DismissTipForCapture();

            // Painéis em outros lugares (o jogador arrasta pela barrinha do alto).
            _view.MovePanelForCapture(0, 520, 60);
            _view.MovePanelForCapture(1, -420, 200);
            _view.MovePanelForCapture(2, 700, 120);
            yield return new WaitForSeconds(0.3f);
            yield return Capture("m10-paineis-movidos");
            _view.MovePanelForCapture(0, 0, 0);
            _view.MovePanelForCapture(1, 0, 0);
            _view.MovePanelForCapture(2, 0, 0);
            _view.ShowToastForCapture("victory");
            yield return new WaitForSeconds(1.0f);
            yield return Capture("m6-aviso-conquista");

            // Elementos da tela com tamanho e opacidade ajustados (o jogador escolhe em Interface e controles).
            _view.ApplyPartDemoForCapture(true);
            _view.ReplayBannerForCapture();
            _view.ShowToastForCapture("victory");
            yield return new WaitForSeconds(0.8f);
            yield return Capture("m14-elementos-ajustados");
            _view.ApplyPartDemoForCapture(false);
            yield return new WaitForSeconds(1.2f);

            GameSession session = _view != null ? _view.Session : null;

            if (session == null)
            {
                Application.Quit();
                yield break;
            }

            int targeted = FindTargetedCard(session);

            if (targeted >= 0)
            {
                _view.SelectCardForCapture(targeted);
                yield return new WaitForSeconds(0.6f);
                yield return Capture("02-escolhendo-alvo");
                _view.ClearSelection();
            }

            int shot = 3;

            // Carta ampliada (o que aparece ao passar o mouse numa carta da mão).
            _view.ForceHoverCard(0);
            yield return new WaitForSeconds(0.5f);
            yield return Capture($"{shot++:00}-carta-ampliada");
            _view.ForceHoverCard(-1);

            // Grimório aberto (a lista de receitas e o que cada uma faz).
            _view.SetGrimoireOpen(true);
            yield return new WaitForSeconds(0.5f);
            yield return Capture($"{shot++:00}-grimorio");
            _view.SetGrimoireScroll(100000f);
            yield return new WaitForSeconds(0.3f);
            yield return Capture($"{shot++:00}-grimorio-fim");
            _view.SetGrimoireOpen(false);

            for (int turn = 0; turn < MaxTurns && session.Turns.State == TurnState.AwaitingPlayer; turn++)
            {
                if (session.Rewards.HasPending)
                {
                    // A Oferenda Divina: mostra o modal e depois leva a primeira carta, como um jogador faria.
                    yield return new WaitForSeconds(1.6f);
                    yield return Capture($"{shot++:00}-oferenda");
                    session.Rewards.Choose(0);
                    yield return new WaitForSeconds(0.4f);
                }

                if (turn == 3)
                {
                    // Só para a captura: tira vida do Núcleo direto, para mostrar corações parciais, o rastro do dano e a pulsação.
                    session.DivineCore.TakeDamage(session.DivineCore.CurrentHealth - 6);
                    yield return new WaitForSeconds(0.25f);
                    yield return Capture($"{shot++:00}-coracoes-dano");
                    yield return new WaitForSeconds(1.2f);
                    yield return Capture($"{shot++:00}-coracoes-vida-baixa");
                }

                if (turn == 1)
                {
                    // Só para a captura: monta uma Forja e um Golem direto pela alquimia (sem gastar cartas),
                    // para os efeitos aparecerem nos prints mesmo que a mão sorteada não ajude.
                    SeedAlchemyForDemo(session);
                    yield return new WaitForSeconds(0.5f);
                    yield return Capture($"{shot++:00}-alquimia");
                }

                if (turn == 4)
                {
                    // Intervenção Divina: congela os Ermos (a previsão e o painel passam a mostrar isso).
                    session.Faith.Add(5);
                    session.RingControl.TryFreeze(RingType.OuterWilderness);
                    yield return new WaitForSeconds(0.5f);
                    yield return Capture($"{shot++:00}-anel-congelado");
                }

                while (PlayOne(session))
                {
                    yield return new WaitForSeconds(0.3f);
                }

                if (turn == 2)
                {
                    yield return Capture($"{shot++:00}-cartas-jogadas");
                }

                session.Player.EndTurn();
                yield return new WaitForSeconds(0.9f);
                yield return Capture($"{shot++:00}-turno{session.Turns.TurnNumber}");
                yield return new WaitForSeconds(1.4f);
            }

            yield return Capture($"{shot++:00}-final");

            // As duas telas de fim de jogo pintadas (prévia: não encerra a partida de verdade).
            _view.PreviewGameOver(false);
            yield return new WaitForSeconds(0.5f);
            yield return Capture($"{shot++:00}-derrota");
            _view.PreviewGameOver(true);
            yield return new WaitForSeconds(0.5f);
            yield return Capture($"{shot:00}-vitoria");
            Application.Quit();
        }

        private IEnumerator Capture(string name)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(_directory, name + ".png"));
            yield return new WaitForEndOfFrame();
            yield return null;
        }

        private static void SeedAlchemyForDemo(GameSession session)
        {
            TectonicSector forge = session.Board.GetSectorAt(RingType.InnerSanctuary, 1);
            session.Alchemy.ApplyConcept(forge, ConceptType.Iron);
            session.Alchemy.ApplyConcept(forge, ConceptType.Fire);

            TectonicSector golem = session.Board.GetSectorAt(RingType.MiddleCivilization, 4);
            session.Alchemy.ApplyConcept(golem, ConceptType.Flesh);
            session.Alchemy.ApplyConcept(golem, ConceptType.Iron);

            TectonicSector saint = session.Board.GetSectorAt(RingType.MiddleCivilization, 6);
            session.Alchemy.ApplyConcept(saint, ConceptType.Flesh);
            session.Alchemy.ApplyConcept(saint, ConceptType.Faith);
        }

        private static int FindTargetedCard(GameSession session)
        {
            for (int i = 0; i < session.Deck.Hand.Count; i++)
            {
                if (!session.Deck.Hand[i].IsGlobal() && session.Faith.CanAfford(session.Deck.Hand[i].Cost))
                {
                    return i;
                }
            }

            return -1;
        }

        private static bool PlayOne(GameSession session)
        {
            for (int i = 0; i < session.Deck.Hand.Count; i++)
            {
                if (session.Deck.Hand[i].IsGlobal())
                {
                    if (session.Player.PlayFromHand(i, null) == CardPlayOutcome.Played)
                    {
                        return true;
                    }

                    continue;
                }

                foreach (TectonicSector sector in session.Board.GetAllSectors())
                {
                    if (session.Player.Preview(i, sector) == CardPlayOutcome.Played)
                    {
                        return session.Player.PlayFromHand(i, sector) == CardPlayOutcome.Played;
                    }
                }
            }

            return false;
        }
    }
}
