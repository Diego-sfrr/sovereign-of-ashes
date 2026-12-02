using System;
using System.Globalization;
using System.Text;

namespace SovereignOfAshes.Session
{
    /// <summary>
    /// Dificuldade da partida.
    /// </summary>
    public enum Difficulty
    {
        /// <summary>Mais vida e Fé iniciais, invasões mais brandas.</summary>
        Easy = 0,

        /// <summary>Equilíbrio padrão do jogo.</summary>
        Normal = 1,

        /// <summary>Menos vida e Fé, invasões que crescem mais rápido.</summary>
        Hard = 2
    }

    /// <summary>
    /// Velocidade das animações (rotação dos anéis, marcha dos invasores). Não muda nenhuma regra.
    /// </summary>
    public enum AnimationSpeed
    {
        /// <summary>Velocidade padrão.</summary>
        Normal = 0,

        /// <summary>O dobro da velocidade.</summary>
        Fast = 1
    }

    /// <summary>
    /// Elementos da tela de jogo que o jogador pode deixar menores, maiores, discretos (translúcidos) ou ocultos
    /// em Configurações &gt; Interface e controles.
    /// </summary>
    public enum HudPart
    {
        /// <summary>Painel da esquerda (civilizações e invasores).</summary>
        Civilizations = 0,

        /// <summary>Painel da direita (Crônica).</summary>
        Chronicle = 1,

        /// <summary>Painel da Intervenção Divina.</summary>
        Intervention = 2,

        /// <summary>Legenda dos anéis ao lado do tabuleiro.</summary>
        Legend = 3,

        /// <summary>Faixa "TURNO N" que cruza a tela a cada turno.</summary>
        TurnBanner = 4,

        /// <summary>Linha de texto de ajuda logo acima da mão ("Escolha uma carta...").</summary>
        Hints = 5,

        /// <summary>Painel de dica guiada (aparece no alto da tela quando uma mecânica surge pela primeira vez).</summary>
        Tips = 6,

        /// <summary>Aviso de conquista desbloqueada.</summary>
        Toasts = 7,

        /// <summary>Botões do alto da tela (Mais info, Pausa e Grimório).</summary>
        TopButtons = 8,

        /// <summary>Cartas da mão.</summary>
        Hand = 9,

        /// <summary>Botão ENCERRAR TURNO.</summary>
        EndTurn = 10
    }

    /// <summary>
    /// Modo de jogo.
    /// </summary>
    public enum GameMode
    {
        /// <summary>Sobreviver a um número fixo de turnos.</summary>
        Standard = 0,

        /// <summary>Hardcore infinito: ondas que nunca acabam; vale o recorde de turnos.</summary>
        Endless = 1
    }

    /// <summary>
    /// Preferências do jogador, em dados puros. Sabe se transformar em texto e voltar, tolerando
    /// texto vazio, desconhecido ou corrompido (cai nos valores padrão em vez de lançar exceção).
    /// </summary>
    public sealed class GameSettings
    {
        /// <summary>Maior semente aceita (9 dígitos cabem em qualquer campo de texto e em <see cref="int"/>).</summary>
        public const int MaxSeed = 999999999;

        private int _seed;
        private int _bestEndlessTurn;
        private int _musicVolume = 6;
        private int _sfxVolume = 8;

        /// <summary>Máscara de bits dos painéis recolhidos na partida (a interface decide o significado de cada bit). Salva.</summary>
        public int PanelsCollapsed { get; set; }

        /// <summary>Elementos do HUD que o jogador pode ocultar (máscara de bits de <see cref="HiddenElements"/>).</summary>
        public const int HideCivilizations = 1, HideChronicle = 2, HideIntervention = 4, HideHints = 8,
            HidePauseButton = 16, HideGrimoireButton = 32, HidePiles = 64, HideCommandments = 128,
            HideLegend = 256, HideTurnBanner = 512, HideToasts = 1024;

        /// <summary>Bits de <see cref="HiddenElements"/> que existem desde a primeira versão do HUD simples.</summary>
        public const int ClassicHideMask = 255;

        /// <summary>Todos os bits de ocultar que existem hoje.</summary>
        public const int AllHideMask = 2047;

        /// <summary>
        /// HUD simples (padrão): só o essencial na tela. Crônica e Mandamentos ficam ocultos e as pilhas viram um resumo;
        /// a Intervenção aparece recolhida a partir do turno 2.
        /// </summary>
        public const int SimpleHud = HideChronicle | HidePiles | HideCommandments;

        private static readonly float[] UiScaleFactors = { 0.75f, 0.9f, 1f, 1.15f };

        private int _uiScaleIndex = 2;

        /// <summary>Tamanho da interface durante a partida: 0 = menor, 1 = pequena, 2 = normal, 3 = grande. Salvo.</summary>
        public int UiScaleIndex
        {
            get => _uiScaleIndex;
            set => _uiScaleIndex = Math.Max(0, Math.Min(UiScaleFactors.Length - 1, value));
        }

        /// <summary>Multiplicador do tamanho da interface na partida (0,75 a 1,15).</summary>
        public float UiScale => UiScaleFactors[_uiScaleIndex];

        /// <summary>Folhagem decorativa (vinhas, galhos e folhas nos painéis, no menu e no tabuleiro). Salvo.</summary>
        public bool Foliage { get; set; } = true;

        /// <summary>Cores do jogo: 0 = Esmeralda (padrão, mais verde), 1 = Brasa (as cores originais, douradas). Salvo.</summary>
        public int ColorTheme { get; set; }

        /// <summary>Dicas curtas no momento em que cada mecânica aparece pela primeira vez. Salvo.</summary>
        public bool GuidedTips { get; set; } = true;

        /// <summary>Máscara das dicas guiadas já vistas (uma por bit). Salvo.</summary>
        public int TipsSeen { get; set; }

        /// <summary>Quantas partidas de verdade (fora do tutorial) o jogador já começou. Salvo.</summary>
        public int GamesStarted { get; set; }

        /// <summary>Máscara dos elementos do HUD ocultos pelo jogador (<c>Hide*</c>). Salvo.</summary>
        public int HiddenElements { get; set; } = SimpleHud;

        /// <summary>Quantos elementos (<see cref="HudPart"/>) têm tamanho e visibilidade ajustáveis.</summary>
        public const int HudPartCount = 11;

        /// <summary>Menor tamanho de um elemento, em porcentagem.</summary>
        public const int MinPartScale = 60;

        /// <summary>Maior tamanho de um elemento, em porcentagem.</summary>
        public const int MaxPartScale = 140;

        /// <summary>Passo de ajuste do tamanho, em porcentagem.</summary>
        public const int PartScaleStep = 10;

        /// <summary>Opacidade de um elemento no modo discreto.</summary>
        public const float DimAlpha = 0.42f;

        private readonly int[] _partScale = NewPartScales();

        private int _dimmedParts;

        private static int[] NewPartScales()
        {
            var scales = new int[HudPartCount];

            for (int i = 0; i < scales.Length; i++)
            {
                scales[i] = 100;
            }

            return scales;
        }

        /// <summary>Tamanho de um elemento da tela, em porcentagem (100 = normal). Salvo.</summary>
        /// <param name="part">Elemento.</param>
        /// <returns>Valor entre <see cref="MinPartScale"/> e <see cref="MaxPartScale"/>.</returns>
        public int GetPartScale(HudPart part) => IsValidPart(part) ? _partScale[(int)part] : 100;

        /// <summary>Multiplicador de tamanho de um elemento (1 = normal).</summary>
        /// <param name="part">Elemento.</param>
        /// <returns>Fator entre 0,6 e 1,4.</returns>
        public float GetPartScaleFactor(HudPart part) => GetPartScale(part) / 100f;

        /// <summary>Define o tamanho de um elemento; o valor é arredondado ao passo e mantido dentro dos limites.</summary>
        /// <param name="part">Elemento.</param>
        /// <param name="percent">Porcentagem desejada.</param>
        public void SetPartScale(HudPart part, int percent)
        {
            if (!IsValidPart(part))
            {
                return;
            }

            int snapped = (int)Math.Round(percent / (double)PartScaleStep) * PartScaleStep;
            _partScale[(int)part] = Math.Max(MinPartScale, Math.Min(MaxPartScale, snapped));
        }

        /// <summary>Máscara dos elementos no modo discreto (bit <c>1 &lt;&lt; (int)HudPart</c>). Salvo.</summary>
        public int DimmedParts
        {
            get => _dimmedParts;
            set => _dimmedParts = Math.Max(0, value) & ((1 << HudPartCount) - 1);
        }

        /// <summary>Se o elemento está no modo discreto (translúcido).</summary>
        /// <param name="part">Elemento.</param>
        /// <returns><c>true</c> se estiver discreto.</returns>
        public bool IsPartDimmed(HudPart part) => IsValidPart(part) && (_dimmedParts & (1 << (int)part)) != 0;

        /// <summary>Liga ou desliga o modo discreto de um elemento.</summary>
        /// <param name="part">Elemento.</param>
        /// <param name="dimmed">Se deve ficar discreto.</param>
        public void SetPartDimmed(HudPart part, bool dimmed)
        {
            if (!IsValidPart(part))
            {
                return;
            }

            int bit = 1 << (int)part;
            _dimmedParts = dimmed ? _dimmedParts | bit : _dimmedParts & ~bit;
        }

        /// <summary>Devolve todos os elementos ao tamanho normal e à opacidade total (não mexe em quais estão ocultos).</summary>
        public void ResetPartLayout()
        {
            for (int i = 0; i < _partScale.Length; i++)
            {
                _partScale[i] = 100;
            }

            _dimmedParts = 0;
        }

        /// <summary>Se algum elemento está com tamanho diferente do normal ou no modo discreto.</summary>
        public bool HasCustomPartLayout
        {
            get
            {
                for (int i = 0; i < _partScale.Length; i++)
                {
                    if (_partScale[i] != 100)
                    {
                        return true;
                    }
                }

                return _dimmedParts != 0;
            }
        }

        private static bool IsValidPart(HudPart part) => (int)part >= 0 && (int)part < HudPartCount;

        /// <summary>Quantos painéis do HUD podem mudar de lugar (Civilizações, Crônica e Intervenção).</summary>
        public const int MovablePanels = 3;

        private readonly int[] _panelOffsets = new int[MovablePanels * 2];

        /// <summary>Deslocamento (em pontos da interface) de um painel em relação à posição padrão. Salvo.</summary>
        /// <param name="panel">Índice do painel (0 a <see cref="MovablePanels"/> - 1).</param>
        /// <returns>X e Y do deslocamento (0, 0 = lugar padrão).</returns>
        public (int X, int Y) GetPanelOffset(int panel) =>
            panel < 0 || panel >= MovablePanels ? (0, 0) : (_panelOffsets[panel * 2], _panelOffsets[panel * 2 + 1]);

        /// <summary>Define o deslocamento de um painel (limitado a ±4000).</summary>
        /// <param name="panel">Índice do painel.</param>
        /// <param name="x">Deslocamento horizontal.</param>
        /// <param name="y">Deslocamento vertical.</param>
        public void SetPanelOffset(int panel, int x, int y)
        {
            if (panel < 0 || panel >= MovablePanels)
            {
                return;
            }

            _panelOffsets[panel * 2] = Math.Max(-4000, Math.Min(4000, x));
            _panelOffsets[panel * 2 + 1] = Math.Max(-4000, Math.Min(4000, y));
        }

        /// <summary>Se o jogador já concluiu o tutorial (o menu destaca o botão enquanto for falso). Salvo.</summary>
        public bool TutorialDone { get; set; }

        /// <summary>Volume da música, de 0 (mudo) a 10.</summary>
        public int MusicVolume
        {
            get => _musicVolume;
            set => _musicVolume = Math.Max(0, Math.Min(10, value));
        }

        /// <summary>Volume dos efeitos sonoros, de 0 (mudo) a 10.</summary>
        public int SfxVolume
        {
            get => _sfxVolume;
            set => _sfxVolume = Math.Max(0, Math.Min(10, value));
        }

        /// <summary>Ganho da música em [0, 1].</summary>
        public float MusicGain => _musicVolume / 10f;

        /// <summary>Ganho dos efeitos em [0, 1].</summary>
        public float SfxGain => _sfxVolume / 10f;

        /// <summary>Modo da próxima partida. Não é salvo: o menu escolhe o modo pelo botão que o jogador aperta.</summary>
        public GameMode Mode { get; set; } = GameMode.Standard;

        /// <summary>Civilização escolhida para a próxima partida (<c>null</c> = Filhos da Cinza). Não é salva.</summary>
        public string CivilizationId { get; set; }

        /// <summary>Pacto escolhido para a próxima partida (<c>null</c> = sem pacto). Não é salvo.</summary>
        public string CovenantId { get; set; }

        /// <summary>Recorde do modo infinito (turnos sobrevividos). Salvo.</summary>
        public int BestEndlessTurn
        {
            get => _bestEndlessTurn;
            set => _bestEndlessTurn = Math.Max(0, Math.Min(999999, value));
        }

        /// <summary>Dificuldade das próximas partidas.</summary>
        public Difficulty Difficulty { get; set; } = Difficulty.Normal;

        /// <summary>Tela cheia.</summary>
        public bool Fullscreen { get; set; }

        /// <summary>Velocidade das animações.</summary>
        public AnimationSpeed Animation { get; set; } = AnimationSpeed.Normal;

        /// <summary>
        /// Semente do embaralhamento e dos invasores. 0 = partida aleatória; o mesmo número repete a mesma partida.
        /// O valor é sempre mantido em [0, <see cref="MaxSeed"/>].
        /// </summary>
        public int Seed
        {
            get => _seed;
            set => _seed = Math.Max(0, Math.Min(MaxSeed, value));
        }

        /// <summary>Multiplicador de velocidade das animações (1 ou 2).</summary>
        public float AnimationMultiplier => Animation == AnimationSpeed.Fast ? 2f : 1f;

        /// <summary>
        /// Cria uma cópia independente.
        /// </summary>
        /// <returns>Nova instância com os mesmos valores.</returns>
        public GameSettings Clone()
        {
            var copy = new GameSettings
            {
                Difficulty = Difficulty,
                Fullscreen = Fullscreen,
                Animation = Animation,
                Seed = Seed,
                Mode = Mode,
                CovenantId = CovenantId,
                CivilizationId = CivilizationId,
                MusicVolume = MusicVolume,
                SfxVolume = SfxVolume,
                PanelsCollapsed = PanelsCollapsed,
                TutorialDone = TutorialDone,
                UiScaleIndex = UiScaleIndex,
                HiddenElements = HiddenElements,
                GuidedTips = GuidedTips,
                ColorTheme = ColorTheme,
                Foliage = Foliage,
                TipsSeen = TipsSeen,
                GamesStarted = GamesStarted,
                BestEndlessTurn = BestEndlessTurn
            };

            Array.Copy(_panelOffsets, copy._panelOffsets, _panelOffsets.Length);
            Array.Copy(_partScale, copy._partScale, _partScale.Length);
            copy._dimmedParts = _dimmedParts;
            return copy;
        }

        /// <summary>
        /// Converte em texto no formato <c>chave=valor;chave=valor</c>.
        /// </summary>
        /// <returns>Texto pronto para guardar.</returns>
        public string Serialize()
        {
            var text = new StringBuilder();
            text.Append("difficulty=").Append((int)Difficulty);
            text.Append(";fullscreen=").Append(Fullscreen ? 1 : 0);
            text.Append(";animation=").Append((int)Animation);
            text.Append(";seed=").Append(Seed.ToString(CultureInfo.InvariantCulture));
            text.Append(";best=").Append(BestEndlessTurn.ToString(CultureInfo.InvariantCulture));
            text.Append(";music=").Append(MusicVolume.ToString(CultureInfo.InvariantCulture));
            text.Append(";sfx=").Append(SfxVolume.ToString(CultureInfo.InvariantCulture));
            text.Append(";panels=").Append(PanelsCollapsed.ToString(CultureInfo.InvariantCulture));
            text.Append(";tutorial=").Append(TutorialDone ? 1 : 0);
            text.Append(";uis=").Append(UiScaleIndex.ToString(CultureInfo.InvariantCulture));
            text.Append(";hid=").Append(HiddenElements.ToString(CultureInfo.InvariantCulture));
            text.Append(";tips=").Append(GuidedTips ? 1 : 0);
            text.Append(";col=").Append(ColorTheme.ToString(CultureInfo.InvariantCulture));
            text.Append(";fol=").Append(Foliage ? 1 : 0);
            text.Append(";seen=").Append(TipsSeen.ToString(CultureInfo.InvariantCulture));
            text.Append(";games=").Append(GamesStarted.ToString(CultureInfo.InvariantCulture));

            for (int i = 0; i < _panelOffsets.Length; i++)
            {
                text.Append(";po").Append(i).Append('=').Append(_panelOffsets[i].ToString(CultureInfo.InvariantCulture));
            }

            text.Append(";dim=").Append(DimmedParts.ToString(CultureInfo.InvariantCulture));

            for (int i = 0; i < _partScale.Length; i++)
            {
                text.Append(";ps").Append(i).Append('=').Append(_partScale[i].ToString(CultureInfo.InvariantCulture));
            }

            return text.ToString();
        }

        /// <summary>
        /// Lê as preferências de um texto produzido por <see cref="Serialize"/>.
        /// Campos ausentes, inválidos ou fora do intervalo ficam com o valor padrão; nunca lança exceção.
        /// </summary>
        /// <param name="text">Texto (pode ser nulo ou vazio).</param>
        /// <returns>As preferências lidas.</returns>
        public static GameSettings Parse(string text)
        {
            var settings = new GameSettings();

            if (string.IsNullOrWhiteSpace(text))
            {
                return settings;
            }

            foreach (string pair in text.Split(';'))
            {
                int separator = pair.IndexOf('=');

                if (separator <= 0)
                {
                    continue;
                }

                string key = pair.Substring(0, separator).Trim().ToLowerInvariant();
                string value = pair.Substring(separator + 1).Trim();

                if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number))
                {
                    continue;
                }

                switch (key)
                {
                    case "difficulty":
                        if (Enum.IsDefined(typeof(Difficulty), number))
                        {
                            settings.Difficulty = (Difficulty)number;
                        }

                        break;
                    case "fullscreen":
                        settings.Fullscreen = number != 0;
                        break;
                    case "animation":
                        if (Enum.IsDefined(typeof(AnimationSpeed), number))
                        {
                            settings.Animation = (AnimationSpeed)number;
                        }

                        break;
                    case "seed":
                        settings.Seed = number;
                        break;
                    case "best":
                        settings.BestEndlessTurn = number;
                        break;
                    case "music":
                        settings.MusicVolume = number;
                        break;
                    case "sfx":
                        settings.SfxVolume = number;
                        break;
                    case "panels":
                        settings.PanelsCollapsed = Math.Max(0, number);
                        break;
                    case "tutorial":
                        settings.TutorialDone = number != 0;
                        break;
                    case "uis":
                        settings.UiScaleIndex = number;
                        break;
                    case "hid":
                        settings.HiddenElements = Math.Max(0, number) & AllHideMask;
                        break;
                    case "tips":
                        settings.GuidedTips = number != 0;
                        break;
                    case "col":
                        settings.ColorTheme = Math.Max(0, Math.Min(1, number));
                        break;
                    case "fol":
                        settings.Foliage = number != 0;
                        break;
                    case "dim":
                        settings.DimmedParts = number;
                        break;
                    case "seen":
                        settings.TipsSeen = Math.Max(0, number);
                        break;
                    case "games":
                        settings.GamesStarted = Math.Max(0, Math.Min(1000000, number));
                        break;
                    default:
                        // ps0, ps1...: tamanho de cada elemento da tela (índice de HudPart).
                        if (key.Length >= 3 && key.StartsWith("ps") &&
                            int.TryParse(key.Substring(2), NumberStyles.None, CultureInfo.InvariantCulture, out int partIndex))
                        {
                            settings.SetPartScale((HudPart)partIndex, number);
                            break;
                        }

                        // po0..po5: deslocamento dos painéis (x e y de cada um).
                        if (key.Length == 3 && key.StartsWith("po") && key[2] >= '0' && key[2] <= '5')
                        {
                            int index = key[2] - '0';
                            (int X, int Y) current = settings.GetPanelOffset(index / 2);
                            settings.SetPanelOffset(index / 2, index % 2 == 0 ? number : current.X, index % 2 == 0 ? current.Y : number);
                        }

                        break;
                }
            }

            return settings;
        }
    }

    /// <summary>
    /// Onde as preferências ficam guardadas entre uma execução e outra (abstração: o jogo usa PlayerPrefs; os testes, memória).
    /// </summary>
    public interface ISettingsStore
    {
        /// <summary>Lê o texto guardado, ou vazio se não houver.</summary>
        /// <returns>Texto guardado.</returns>
        string Load();

        /// <summary>Guarda o texto.</summary>
        /// <param name="text">Texto das preferências.</param>
        void Save(string text);
    }

    /// <summary>
    /// Armazenamento em memória (testes e ambientes sem persistência).
    /// </summary>
    public sealed class InMemorySettingsStore : ISettingsStore
    {
        private string _text = string.Empty;

        /// <inheritdoc />
        public string Load() => _text;

        /// <inheritdoc />
        public void Save(string text) => _text = text ?? string.Empty;
    }
}
