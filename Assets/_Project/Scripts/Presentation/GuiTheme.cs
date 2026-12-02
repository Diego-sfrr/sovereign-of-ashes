using System;
using UnityEngine;

namespace SovereignOfAshes.Presentation
{
    /// <summary>Paletas de cores do jogo.</summary>
    public enum PaletteKind
    {
        /// <summary>Esmeralda: verdes e azinhavre, mais vivo (padrão).</summary>
        Emerald = 0,

        /// <summary>Brasa: as cores originais, douradas.</summary>
        Ember = 1
    }

    /// <summary>Níveis de destaque de um botão.</summary>
    public enum ButtonTier
    {
        /// <summary>Ação principal: carmesim com borda de ouro e brilho pulsante.</summary>
        Primary,

        /// <summary>Ação comum: obsidiana com borda de bronze.</summary>
        Secondary,

        /// <summary>Opção escolhida num grupo: tom quente com borda de ouro.</summary>
        Selected,

        /// <summary>Link discreto: sem caixa, só aparece ao passar o mouse.</summary>
        Quiet
    }

    /// <summary>
    /// Paleta, estilos e primitivas de desenho do HUD (IMGUI) em fantasia sombria: carvão, bronze, ouro velho e brasa.
    /// Deve ser criado dentro de <c>OnGUI</c>, pois depende de <see cref="GUI.skin"/>.
    /// </summary>
    public sealed class GuiTheme : IDisposable
    {
        /// <summary>Fundo da câmera.</summary>
        public static readonly Color Background = new Color(0.035f, 0.03f, 0.045f);

        /// <summary>Cor de destaque (títulos, seleção, foco): jade na paleta Esmeralda, ouro velho na Brasa.</summary>
        public static Color Gold { get; private set; }

        /// <summary>Cor das molduras: azinhavre (verde-bronze) na Esmeralda, bronze na Brasa.</summary>
        public static Color Bronze { get; private set; }

        /// <summary>Preenchimento de painel.</summary>
        public static Color PanelFill { get; private set; }

        /// <summary>Topo do degradê dos painéis.</summary>
        public static Color PanelTop { get; private set; }

        /// <summary>Base do degradê dos painéis.</summary>
        public static Color PanelBottom { get; private set; }

        /// <summary>Texto comum.</summary>
        public static Color Text { get; private set; }

        /// <summary>Texto secundário.</summary>
        public static Color TextDim { get; private set; }

        /// <summary>Fundo escuro de pequenos controles e marcadores.</summary>
        public static Color Chrome { get; private set; }

        /// <summary>Fundo de controle com o mouse em cima.</summary>
        public static Color ChromeHover { get; private set; }

        /// <summary>Fundo de controle escolhido ou ativo.</summary>
        public static Color ChromeSelected { get; private set; }

        /// <summary>Quase preto na cor da paleta (fundos de cartões e barras vazias).</summary>
        public static Color Ink { get; private set; }

        /// <summary>Texto de botão normal.</summary>
        public static Color Parchment { get; private set; }

        /// <summary>Texto de links discretos.</summary>
        public static Color LinkDim { get; private set; }

        /// <summary>Cor da vinheta atrás do menu.</summary>
        public static Color ScrimColor { get; private set; }

        /// <summary>Multiplicador das pinturas de fundo (reduz o amarelo na Esmeralda).</summary>
        public static Color BackdropTint { get; private set; }

        /// <summary>Multiplicador do fundo pintado dentro da partida (passa de 1 na Esmeralda para realçar o verde).</summary>
        public static Color BoardBackdropTint { get; private set; }

        /// <summary>Quanto escurecer as pinturas de fundo dos menus (1 = como antes).</summary>
        public static float BackdropDim { get; private set; }

        /// <summary>Topo da barra superior.</summary>
        public static Color BarTop { get; private set; }

        /// <summary>Base da barra superior.</summary>
        public static Color BarBottom { get; private set; }

        /// <summary>Degradê dos botões comuns (topo).</summary>
        public static Color ButtonTop { get; private set; }

        /// <summary>Degradê dos botões comuns (base).</summary>
        public static Color ButtonBottom { get; private set; }

        /// <summary>Borda dos botões comuns.</summary>
        public static Color ButtonBorder { get; private set; }

        /// <summary>Borda dos botões com o mouse em cima.</summary>
        public static Color ButtonHoverBorder { get; private set; }

        /// <summary>Degradê dos botões escolhidos (topo).</summary>
        public static Color SelectedTop { get; private set; }

        /// <summary>Degradê dos botões escolhidos (base).</summary>
        public static Color SelectedBottom { get; private set; }

        /// <summary>Brilho pulsante do botão principal.</summary>
        public static Color Glow { get; private set; }

        /// <summary>Cor do Núcleo Divino com a vida cheia.</summary>
        public static Color CoreHealthy { get; private set; }

        /// <summary>Cor do halo do Núcleo.</summary>
        public static Color HaloColor { get; private set; }

        /// <summary>Realce do anel interno.</summary>
        public static Color InnerRingTint { get; private set; }

        /// <summary>Realce do anel do meio.</summary>
        public static Color MiddleRingTint { get; private set; }

        /// <summary>Realce do anel externo.</summary>
        public static Color OuterRingTint { get; private set; }

        /// <summary>Realce dos alvos válidos de uma carta.</summary>
        public static Color TargetTint { get; private set; }

        /// <summary>Paleta em uso.</summary>
        public static PaletteKind Palette { get; private set; }

        /// <summary>Se a folhagem decorativa (vinhas, galhos, folhas) é desenhada.</summary>
        public static bool FoliageEnabled { get; set; } = true;

        /// <summary>Caule da folhagem.</summary>
        public static Color FoliageStem { get; private set; }

        /// <summary>Verde escuro das folhas.</summary>
        public static Color FoliageDark { get; private set; }

        /// <summary>Verde claro das folhas.</summary>
        public static Color FoliageLight { get; private set; }

        /// <summary>Florzinhas da folhagem.</summary>
        public static Color FoliageBloom { get; private set; }

        static GuiTheme()
        {
            ApplyPalette(PaletteKind.Emerald);
        }

        /// <summary>
        /// Troca a paleta de cores. Chame antes de criar o tema e o tabuleiro (no começo do jogo): quem já foi desenhado
        /// mantém as cores antigas.
        /// </summary>
        /// <param name="kind">Paleta.</param>
        public static void SetPalette(PaletteKind kind) => ApplyPalette(kind);

        /// <summary>Cores do terreno de um anel (escuro, médio, claro). 0 = interno, 1 = meio, 2 = externo.</summary>
        /// <param name="ring">Índice do anel.</param>
        /// <returns>As três cores.</returns>
        public static (Color Dark, Color Mid, Color Light) RingColors(int ring)
        {
            bool emerald = Palette == PaletteKind.Emerald;

            switch (ring)
            {
                case 0:
                    return emerald
                        ? (new Color(0.12f, 0.34f, 0.24f), new Color(0.34f, 0.66f, 0.50f), new Color(0.70f, 0.92f, 0.78f))
                        : (new Color(0.42f, 0.32f, 0.16f), new Color(0.72f, 0.58f, 0.32f), new Color(0.93f, 0.84f, 0.60f));
                case 1:
                    return emerald
                        ? (new Color(0.06f, 0.13f, 0.19f), new Color(0.12f, 0.27f, 0.36f), new Color(0.26f, 0.48f, 0.60f))
                        : (new Color(0.10f, 0.18f, 0.19f), new Color(0.16f, 0.30f, 0.30f), new Color(0.28f, 0.46f, 0.42f));
                default:
                    return emerald
                        ? (new Color(0.22f, 0.06f, 0.09f), new Color(0.34f, 0.10f, 0.13f), new Color(0.48f, 0.17f, 0.19f))
                        : (new Color(0.20f, 0.07f, 0.07f), new Color(0.33f, 0.12f, 0.10f), new Color(0.46f, 0.20f, 0.14f));
            }
        }

        /// <summary>Mesma cor com outro alfa.</summary>
        /// <param name="color">Cor.</param>
        /// <param name="alpha">Novo alfa.</param>
        /// <returns>A cor com o alfa trocado.</returns>
        public static Color Alpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        private static void ApplyPalette(PaletteKind kind)
        {
            Palette = kind;

            if (kind == PaletteKind.Ember)
            {
                Gold = new Color(0.91f, 0.72f, 0.29f);
                Bronze = new Color(0.47f, 0.33f, 0.17f);
                PanelFill = new Color(0.07f, 0.06f, 0.08f, 0.93f);
                PanelTop = new Color(0.125f, 0.10f, 0.095f, 0.96f);
                PanelBottom = new Color(0.05f, 0.04f, 0.06f, 0.96f);
                Text = new Color(0.93f, 0.89f, 0.82f);
                TextDim = new Color(0.62f, 0.58f, 0.54f);
                Chrome = new Color(0.16f, 0.11f, 0.08f);
                ChromeHover = new Color(0.30f, 0.21f, 0.10f);
                ChromeSelected = new Color(0.34f, 0.22f, 0.08f);
                Ink = new Color(0.08f, 0.065f, 0.08f);
                Parchment = new Color(0.79f, 0.718f, 0.612f);
                LinkDim = new Color(0.60f, 0.545f, 0.478f);
                ScrimColor = new Color(0.02f, 0.012f, 0.018f);
                BackdropTint = Color.white;
                BoardBackdropTint = Color.white;
                BackdropDim = 1f;
                BarTop = new Color(0.14f, 0.105f, 0.085f, 0.98f);
                BarBottom = new Color(0.045f, 0.035f, 0.04f, 0.98f);
                ButtonTop = new Color(0.15f, 0.10f, 0.07f);
                ButtonBottom = new Color(0.07f, 0.045f, 0.035f);
                ButtonBorder = new Color(0.42f, 0.31f, 0.20f);
                ButtonHoverBorder = new Color(0.83f, 0.61f, 0.22f);
                SelectedTop = new Color(0.36f, 0.24f, 0.08f);
                SelectedBottom = new Color(0.17f, 0.10f, 0.04f);
                Glow = new Color(0.96f, 0.73f, 0.26f);
                CoreHealthy = new Color(0.95f, 0.75f, 0.30f);
                HaloColor = new Color(1f, 0.82f, 0.4f);
                InnerRingTint = new Color(1.00f, 0.96f, 0.88f);
                MiddleRingTint = new Color(0.92f, 0.98f, 0.98f);
                OuterRingTint = new Color(1.00f, 0.90f, 0.86f);
                TargetTint = new Color(1f, 0.85f, 0.4f);
                FoliageStem = new Color(0.34f, 0.24f, 0.12f);
                FoliageDark = new Color(0.36f, 0.30f, 0.10f);
                FoliageLight = new Color(0.62f, 0.52f, 0.20f);
                FoliageBloom = new Color(0.95f, 0.62f, 0.30f);
                return;
            }

            // Esmeralda: verdes e azinhavre nas molduras, jade no destaque; o dourado fica só no botão principal.
            Gold = new Color(0.47f, 0.88f, 0.66f);
            Bronze = new Color(0.21f, 0.45f, 0.37f);
            PanelFill = new Color(0.045f, 0.085f, 0.08f, 0.93f);
            PanelTop = new Color(0.075f, 0.14f, 0.125f, 0.96f);
            PanelBottom = new Color(0.03f, 0.06f, 0.06f, 0.96f);
            Text = new Color(0.90f, 0.95f, 0.91f);
            TextDim = new Color(0.58f, 0.67f, 0.63f);
            Chrome = new Color(0.065f, 0.125f, 0.105f);
            ChromeHover = new Color(0.11f, 0.25f, 0.19f);
            ChromeSelected = new Color(0.10f, 0.30f, 0.21f);
            Ink = new Color(0.03f, 0.055f, 0.05f);
            Parchment = new Color(0.78f, 0.88f, 0.83f);
            LinkDim = new Color(0.55f, 0.70f, 0.64f);
            ScrimColor = new Color(0.008f, 0.02f, 0.016f);
            BackdropTint = new Color(0.58f, 1f, 0.86f);
            BoardBackdropTint = new Color(0.60f, 1.22f, 0.95f);
            BackdropDim = 0.62f;
            BarTop = new Color(0.075f, 0.14f, 0.12f, 0.98f);
            BarBottom = new Color(0.025f, 0.05f, 0.045f, 0.98f);
            ButtonTop = new Color(0.075f, 0.15f, 0.125f);
            ButtonBottom = new Color(0.03f, 0.07f, 0.06f);
            ButtonBorder = new Color(0.20f, 0.43f, 0.36f);
            ButtonHoverBorder = new Color(0.36f, 0.80f, 0.58f);
            SelectedTop = new Color(0.10f, 0.32f, 0.22f);
            SelectedBottom = new Color(0.04f, 0.15f, 0.10f);
            Glow = new Color(0.40f, 0.95f, 0.68f);
            CoreHealthy = new Color(0.45f, 0.95f, 0.68f);
            HaloColor = new Color(0.5f, 1f, 0.75f);
            InnerRingTint = new Color(0.96f, 1.00f, 0.97f);
            MiddleRingTint = new Color(0.95f, 0.98f, 1.00f);
            OuterRingTint = new Color(1.00f, 0.95f, 0.93f);
            TargetTint = new Color(0.55f, 1f, 0.72f);
            FoliageStem = new Color(0.20f, 0.36f, 0.20f);
            FoliageDark = new Color(0.11f, 0.44f, 0.22f);
            FoliageLight = new Color(0.34f, 0.78f, 0.40f);
            FoliageBloom = new Color(0.97f, 0.96f, 0.78f);
        }

        /// <summary>Coisas boas para o jogador.</summary>
        public static readonly Color Good = new Color(0.55f, 0.85f, 0.52f);

        /// <summary>Coisas ruins para o jogador.</summary>
        public static readonly Color Bad = new Color(0.95f, 0.38f, 0.32f);

        /// <summary>Cor da Fé.</summary>
        public static readonly Color FaithColor = new Color(0.45f, 0.66f, 1f);

        /// <summary>Cor da Racionalidade.</summary>
        public static readonly Color RationalityColor = new Color(0.97f, 0.62f, 0.22f);

        /// <summary>Fundo de barra.</summary>
        public static readonly Color BarBack = new Color(0.14f, 0.12f, 0.14f);

        private readonly Texture2D _inputTexture;
        private readonly Texture2D _gradient;
        private readonly FoliageSet _foliage;
        private static Font _serifFont;
        private bool _disposed;

        /// <summary>Folhagem pronta para desenhar (cores da paleta atual).</summary>
        public FoliageSet Foliage => _foliage;

        /// <summary>Textura branca 1x1 para desenhar retângulos com <see cref="GUI.color"/>.</summary>
        public Texture2D White { get; }

        /// <summary>Título de seção (ouro).</summary>
        public GUIStyle Title { get; }

        /// <summary>Faixa grande (turno, fim de jogo). Texto branco: a cor vem de <see cref="GUI.color"/>.</summary>
        public GUIStyle Banner { get; }

        /// <summary>Texto comum.</summary>
        public GUIStyle Label { get; }

        /// <summary>Texto pequeno e discreto.</summary>
        public GUIStyle Small { get; }

        /// <summary>Texto centralizado (dicas).</summary>
        public GUIStyle Centered { get; }

        /// <summary>Número grande em branco (a cor vem de <see cref="GUI.color"/>).</summary>
        public GUIStyle Number { get; }

        /// <summary>Número pequeno em branco, centralizado.</summary>
        public GUIStyle SmallNumber { get; }

        /// <summary>Número do custo na gema da carta (branco, centralizado).</summary>
        public GUIStyle CostNumber { get; }

        /// <summary>Números flutuantes (branco; a cor vem de <see cref="GUI.color"/>).</summary>
        public GUIStyle FloatText { get; }

        /// <summary>Título de tela (menus): grande, em negrito e centralizado (branco; a cor vem de <see cref="GUI.color"/>).</summary>
        public GUIStyle Heading { get; }

        /// <summary>Campo de texto (semente), com fundo escuro e texto centralizado.</summary>
        public GUIStyle TextInput { get; }

        /// <summary>Rótulo pequeno em negrito, alinhado à esquerda (branco; a cor vem de <see cref="GUI.color"/>).</summary>
        public GUIStyle Tag { get; }

        /// <summary>Nome da carta ampliada.</summary>
        public GUIStyle CardNameLarge { get; }

        /// <summary>Texto da carta ampliada.</summary>
        public GUIStyle CardBodyLarge { get; }

        /// <summary>Linha de tipo da carta ampliada.</summary>
        public GUIStyle CardTypeLarge { get; }

        /// <summary>Custo na gema da carta ampliada.</summary>
        public GUIStyle CostNumberLarge { get; }

        /// <summary>Nome da carta.</summary>
        public GUIStyle CardName { get; }

        /// <summary>Texto da carta.</summary>
        public GUIStyle CardBody { get; }

        /// <summary>Linha de tipo da carta.</summary>
        public GUIStyle CardType { get; }

        /// <summary>Texto de botão.</summary>
        public GUIStyle ButtonText { get; }

        /// <summary>Texto do botão principal (maior).</summary>
        public GUIStyle ButtonTextLarge { get; }

        /// <summary>Nome do jogo na barra superior (serifado, alinhado à esquerda).</summary>
        public GUIStyle BrandText { get; }

        /// <summary>Texto dos links discretos (rodapé e atalhos).</summary>
        public GUIStyle LinkText { get; }

        /// <summary>
        /// Cria texturas e estilos. Chame apenas dentro de <c>OnGUI</c>.
        /// </summary>
        public GuiTheme()
        {
            White = new Texture2D(1, 1);
            White.SetPixel(0, 0, Color.white);
            White.Apply();

            // Gradiente vertical: opaco no topo e transparente na base (multiplicado pela cor em GUI.color).
            _gradient = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };

            for (int row = 0; row < 64; row++)
            {
                _gradient.SetPixel(0, row, new Color(1f, 1f, 1f, row / 63f));
            }

            _gradient.Apply();
            _serifFont = FindSerifFont();
            _foliage = new FoliageSet(FoliageStem, FoliageDark, FoliageLight, FoliageBloom);

            Title = MakeText(18, Gold, FontStyle.Bold, TextAnchor.UpperLeft, serif: true);
            Banner = MakeText(64, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter, scale: false, serif: true);
            Label = MakeText(14, Text, FontStyle.Normal, TextAnchor.UpperLeft);
            Small = MakeText(13, TextDim, FontStyle.Normal, TextAnchor.UpperLeft);
            Centered = MakeText(16, Text, FontStyle.Normal, TextAnchor.MiddleCenter);
            Number = MakeText(22, Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);
            SmallNumber = MakeText(13, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
            CostNumber = MakeText(20, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter, scale: false);
            Tag = MakeText(13, Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);
            Heading = MakeText(34, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter, scale: false, serif: true);

            _inputTexture = new Texture2D(1, 1);
            _inputTexture.SetPixel(0, 0, new Color(0.10f, 0.08f, 0.11f, 1f));
            _inputTexture.Apply();
            TextInput = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false
            };
            TextInput.normal.background = _inputTexture;
            TextInput.hover.background = _inputTexture;
            TextInput.focused.background = _inputTexture;
            TextInput.normal.textColor = Text;
            TextInput.hover.textColor = Text;
            TextInput.focused.textColor = Color.white;
            // As cartas têm layout fixo (178x240): suas fontes não acompanham o ajuste de fonte do celular.
            CardNameLarge = MakeText(20, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter, scale: false);
            CardBodyLarge = MakeText(17, Text, FontStyle.Normal, TextAnchor.UpperCenter, scale: false);
            CardTypeLarge = MakeText(15, Gold, FontStyle.Italic, TextAnchor.MiddleCenter, scale: false);
            CostNumberLarge = MakeText(28, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter, scale: false);
            FloatText = MakeText(24, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter, scale: false);
            CardName = MakeText(14, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter, scale: false);
            CardBody = MakeText(12, Text, FontStyle.Normal, TextAnchor.UpperCenter, scale: false);
            CardType = MakeText(11, Gold, FontStyle.Italic, TextAnchor.MiddleCenter, scale: false);
            ButtonText = MakeText(20, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter, serif: true);
            ButtonTextLarge = MakeText(28, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter, serif: true);
            BrandText = MakeText(22, Color.white, FontStyle.Bold, TextAnchor.MiddleLeft, scale: false, serif: true);
            LinkText = MakeText(17, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter, serif: true);
        }

        /// <summary>
        /// Opacidade extra de tudo que os auxiliares desenham: o HUD a reduz para os elementos no modo discreto
        /// (ver <c>HudPart</c>). 1 = sem efeito.
        /// </summary>
        public static float PartAlpha { get; set; } = 1f;

        /// <summary>Aplica <see cref="PartAlpha"/> a uma cor (use ao mexer em <c>GUI.color</c> dentro de um elemento do HUD).</summary>
        /// <param name="color">Cor original.</param>
        /// <returns>A cor com o alfa reduzido.</returns>
        public static Color Tint(Color color) =>
            PartAlpha >= 0.999f ? color : new Color(color.r, color.g, color.b, color.a * PartAlpha);

        /// <summary>
        /// Desenha um retângulo sólido.
        /// </summary>
        /// <param name="rect">Área.</param>
        /// <param name="color">Cor.</param>
        public void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = Tint(color);
            GUI.DrawTexture(rect, White);
            GUI.color = previous;
        }

        /// <summary>
        /// Desenha uma moldura em pixel art: borda escura, borda colorida e preenchimento.
        /// </summary>
        /// <param name="rect">Área.</param>
        /// <param name="border">Cor da borda.</param>
        /// <param name="fill">Cor de dentro.</param>
        /// <param name="thickness">Espessura da borda colorida.</param>
        public void Frame(Rect rect, Color border, Color fill, float thickness = 3f)
        {
            Fill(new Rect(rect.x - 2f, rect.y - 2f, rect.width + 4f, rect.height + 4f), new Color(0f, 0f, 0f, 0.85f));
            Fill(rect, border);
            Fill(new Rect(rect.x + thickness, rect.y + thickness, rect.width - thickness * 2f, rect.height - thickness * 2f), fill);

            // Brilho no canto superior (sensação de relevo).
            Fill(new Rect(rect.x + thickness, rect.y + thickness, rect.width - thickness * 2f, 2f), new Color(1f, 1f, 1f, 0.06f));
        }

        /// <summary>Contorno de quatro bordas, sem preencher o miolo (a arte por baixo continua visível).</summary>
        /// <param name="rect">Área.</param>
        /// <param name="color">Cor do contorno.</param>
        /// <param name="thickness">Espessura.</param>
        public void Outline(Rect rect, Color color, float thickness = 3f)
        {
            Fill(new Rect(rect.x, rect.y, rect.width, thickness), color);
            Fill(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            Fill(new Rect(rect.x, rect.y + thickness, thickness, rect.height - thickness * 2f), color);
            Fill(new Rect(rect.xMax - thickness, rect.y + thickness, thickness, rect.height - thickness * 2f), color);
        }

        /// <summary>Painel padrão do HUD: moldura de bronze, filete interno e cantoneiras douradas.</summary>
        /// <param name="rect">Área.</param>
        public void Panel(Rect rect)
        {
            Frame(rect, Bronze, Color.clear, 3f);
            GradientFill(new Rect(rect.x + 3f, rect.y + 3f, rect.width - 6f, rect.height - 6f), PanelTop, PanelBottom);
            Fill(new Rect(rect.x + 8f, rect.y + 8f, rect.width - 16f, 1f), new Color(Gold.r, Gold.g, Gold.b, 0.18f));
            Fill(new Rect(rect.x + 8f, rect.yMax - 9f, rect.width - 16f, 1f), new Color(Gold.r, Gold.g, Gold.b, 0.18f));
            CornerStuds(rect, Gold, 6f, 5f);

            // Galhos com folhas abraçando os cantos superior esquerdo e inferior direito.
            if (FoliageEnabled && rect.width >= 140f && rect.height >= 90f)
            {
                _foliage.DrawSprig(new Rect(rect.x - 10f, rect.y - 10f, 58f, 58f), false, false);
                _foliage.DrawSprig(new Rect(rect.xMax - 48f, rect.yMax - 48f, 58f, 58f), true, true);
            }
        }

        /// <summary>
        /// Desenha quatro pontos nos cantos de uma área (acabamento de moldura).
        /// </summary>
        /// <param name="rect">Área.</param>
        /// <param name="color">Cor.</param>
        /// <param name="size">Lado de cada ponto.</param>
        /// <param name="inset">Distância da borda.</param>
        public void CornerStuds(Rect rect, Color color, float size, float inset)
        {
            Fill(new Rect(rect.x + inset, rect.y + inset, size, size), color);
            Fill(new Rect(rect.xMax - inset - size, rect.y + inset, size, size), color);
            Fill(new Rect(rect.x + inset, rect.yMax - inset - size, size, size), color);
            Fill(new Rect(rect.xMax - inset - size, rect.yMax - inset - size, size, size), color);
        }

        /// <summary>
        /// Divisória horizontal: duas linhas de bronze com um losango dourado no meio.
        /// </summary>
        /// <param name="x">X inicial.</param>
        /// <param name="y">Y.</param>
        /// <param name="width">Largura total.</param>
        public void Divider(float x, float y, float width)
        {
            float half = width * 0.5f;
            var line = new Color(Bronze.r, Bronze.g, Bronze.b, 0.85f);
            Fill(new Rect(x, y + 4f, half - 10f, 1f), line);
            Fill(new Rect(x + half + 10f, y + 4f, half - 10f, 1f), line);

            Matrix4x4 previous = GUI.matrix;
            RotateAroundGuiPivot(45f, new Vector2(x + half, y + 4.5f));
            Fill(new Rect(x + half - 3.5f, y + 1f, 7f, 7f), Gold);
            GUI.matrix = previous;

            if (FoliageEnabled && width >= 160f)
            {
                _foliage.DrawLeaf(new Vector2(x + half - 13f, y + 4.5f), 20f, 192f, 0.95f);
                _foliage.DrawLeaf(new Vector2(x + half + 13f, y + 4.5f), 20f, -12f, 0.95f);
            }
        }

        /// <summary>
        /// Gira o desenho seguinte em torno de um ponto, em coordenadas do GUI (as mesmas do <see cref="Rect"/> usado para desenhar).
        /// O <c>GUIUtility.RotateAroundPivot</c> espera o pivô já em coordenadas de tela; com o HUD escalado
        /// (<c>GUI.matrix</c> com escala) o pivô cru sai deslocado, então convertemos antes.
        /// Guarde <c>GUI.matrix</c> antes e restaure depois.
        /// </summary>
        /// <param name="angleDegrees">Ângulo em graus (positivo = sentido horário na tela).</param>
        /// <param name="guiPivot">Pivô em coordenadas do GUI.</param>
        public static void RotateAroundGuiPivot(float angleDegrees, Vector2 guiPivot)
        {
            Vector3 screen = GUI.matrix.MultiplyPoint3x4(new Vector3(guiPivot.x, guiPivot.y, 0f));
            GUIUtility.RotateAroundPivot(angleDegrees, new Vector2(screen.x, screen.y));
        }

        /// <summary>
        /// Trilha segmentada (uma célula por turno, por exemplo). A última célula é destacada como meta.
        /// </summary>
        /// <param name="rect">Área.</param>
        /// <param name="segments">Quantidade de células.</param>
        /// <param name="filled">Quantas estão preenchidas.</param>
        /// <param name="fillColor">Cor das preenchidas.</param>
        /// <param name="goalColor">Cor da última célula.</param>
        public void SegmentedTrack(Rect rect, int segments, int filled, Color fillColor, Color goalColor)
        {
            if (segments <= 0)
            {
                return;
            }

            const float gap = 2f;
            float cell = (rect.width - gap * (segments - 1)) / segments;

            for (int i = 0; i < segments; i++)
            {
                var cellRect = new Rect(rect.x + i * (cell + gap), rect.y, cell, rect.height);
                bool isGoal = i == segments - 1;
                Color color = i < filled ? fillColor : isGoal ? new Color(goalColor.r, goalColor.g, goalColor.b, 0.55f) : BarBack;
                Fill(cellRect, color);
            }
        }

        /// <summary>
        /// Desenha uma barra de progresso com moldura.
        /// </summary>
        /// <param name="rect">Área.</param>
        /// <param name="fraction">Preenchimento em [0, 1].</param>
        /// <param name="color">Cor do preenchimento.</param>
        public void DrawBar(Rect rect, float fraction, Color color)
        {
            Fill(new Rect(rect.x - 1f, rect.y - 1f, rect.width + 2f, rect.height + 2f), new Color(0f, 0f, 0f, 0.9f));
            Fill(rect, BarBack);
            Fill(new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01(fraction), rect.height), color);
            Fill(new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01(fraction), Mathf.Max(1f, rect.height * 0.3f)), new Color(1f, 1f, 1f, 0.25f));
        }

        /// <summary>
        /// Desenha uma textura com cor/opacidade.
        /// </summary>
        /// <param name="rect">Área.</param>
        /// <param name="texture">Textura.</param>
        /// <param name="tint">Cor multiplicada.</param>
        public void Image(Rect rect, Texture texture, Color tint)
        {
            Color previous = GUI.color;
            GUI.color = Tint(tint);
            GUI.DrawTexture(rect, texture);
            GUI.color = previous;
        }

        /// <summary>
        /// Texto com sombra; a cor final vem de <paramref name="color"/> (o estilo deve ter texto branco).
        /// </summary>
        /// <param name="rect">Área.</param>
        /// <param name="text">Texto sem tags de cor.</param>
        /// <param name="style">Estilo (texto branco).</param>
        /// <param name="color">Cor do texto.</param>
        public void ShadowText(Rect rect, string text, GUIStyle style, Color color)
        {
            Color previous = GUI.color;
            GUI.color = Tint(new Color(0f, 0f, 0f, 0.8f * color.a));
            GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), text, style);
            GUI.color = Tint(color);
            GUI.Label(rect, text, style);
            GUI.color = previous;
        }

        /// <summary>Faixa que escurece do topo (cor cheia) até a base (transparente).</summary>
        /// <param name="rect">Área.</param>
        /// <param name="color">Cor (o alfa é o valor no topo).</param>
        public void FadeDown(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = Tint(color);
            GUI.DrawTexture(rect, _gradient);
            GUI.color = previous;
        }

        /// <summary>Faixa transparente no topo que escurece até a cor cheia na base.</summary>
        /// <param name="rect">Área.</param>
        /// <param name="color">Cor (o alfa é o valor na base).</param>
        public void FadeUp(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = Tint(color);
            GUI.DrawTextureWithTexCoords(rect, _gradient, new Rect(0f, 1f, 1f, -1f));
            GUI.color = previous;
        }

        /// <summary>Preenchimento em degradê vertical entre duas cores opacas.</summary>
        /// <param name="rect">Área.</param>
        /// <param name="top">Cor do topo.</param>
        /// <param name="bottom">Cor da base.</param>
        public void GradientFill(Rect rect, Color top, Color bottom)
        {
            Fill(rect, bottom);
            FadeDown(rect, top);
        }

        private static Color Lighten(Color color, float amount) =>
            new Color(Mathf.Min(1f, color.r + amount), Mathf.Min(1f, color.g + amount), Mathf.Min(1f, color.b + amount), color.a);

        /// <summary>
        /// Desenha o corpo de um botão: sombra, moldura dupla com bisel, degradê e cantoneiras. O texto é por conta de quem chama.
        /// </summary>
        /// <param name="rect">Área.</param>
        /// <param name="tier">Nível de destaque.</param>
        /// <param name="hover">Se o mouse está em cima.</param>
        /// <param name="pulse">Brilho pulsante do botão principal, de 0 a 1.</param>
        public void ButtonSkin(Rect rect, ButtonTier tier, bool hover, float pulse = 0f)
        {
            if (tier == ButtonTier.Quiet)
            {
                if (hover)
                {
                    Fill(rect, new Color(Gold.r, Gold.g, Gold.b, 0.10f));
                    Fill(new Rect(rect.x + 10f, rect.yMax - 3f, rect.width - 20f, 2f), Gold);
                }

                return;
            }

            bool primary = tier == ButtonTier.Primary;
            bool selected = tier == ButtonTier.Selected;
            float lift = hover ? 0.09f : 0f;

            // Sombra projetada.
            Fill(new Rect(rect.x + 3f, rect.y + 4f, rect.width, rect.height), new Color(0f, 0f, 0f, 0.55f));

            if (primary)
            {
                // Brilho de brasa atrás do botão principal.
                float glow = (0.14f + 0.30f * pulse) * (hover ? 1.35f : 1f);
                Fill(new Rect(rect.x - 4f, rect.y - 4f, rect.width + 8f, rect.height + 8f), Alpha(Glow, glow));
            }

            Color border = primary ? new Color(0.92f, 0.74f, 0.36f)
                : selected ? Gold
                : hover ? ButtonHoverBorder : ButtonBorder;
            Color top = primary ? new Color(0.35f, 0.10f, 0.08f) : selected ? SelectedTop : ButtonTop;
            Color bottom = primary ? new Color(0.18f, 0.045f, 0.035f) : selected ? SelectedBottom : ButtonBottom;

            Fill(new Rect(rect.x - 1f, rect.y - 1f, rect.width + 2f, rect.height + 2f), new Color(0f, 0f, 0f, 0.85f));
            Fill(rect, border);

            var inner = new Rect(rect.x + 2f, rect.y + 2f, rect.width - 4f, rect.height - 4f);
            GradientFill(inner, Lighten(top, lift), Lighten(bottom, lift));

            // Bisel: filete claro em cima, escuro embaixo e uma moldura interna fina (metal gravado).
            Fill(new Rect(inner.x, inner.y, inner.width, 1f), new Color(1f, 1f, 1f, 0.14f));
            Fill(new Rect(inner.x, inner.yMax - 1f, inner.width, 1f), new Color(0f, 0f, 0f, 0.45f));

            if (inner.width > 24f && inner.height > 24f)
            {
                Outline(new Rect(inner.x + 3f, inner.y + 3f, inner.width - 6f, inner.height - 6f),
                    Alpha(Color.Lerp(border, Color.white, 0.2f), primary ? 0.45f : 0.30f), 1f);
            }

            if (primary || hover || selected)
            {
                CornerStuds(rect, border, 4f, 6f);
            }

            if (primary && FoliageEnabled && rect.width > 200f)
            {
                _foliage.DrawLeaf(new Vector2(rect.x + 3f, rect.center.y - 2f), 26f, 198f, 0.95f);
                _foliage.DrawLeaf(new Vector2(rect.x + 3f, rect.center.y + 2f), 22f, 158f, 0.95f);
                _foliage.DrawLeaf(new Vector2(rect.xMax - 3f, rect.center.y - 2f), 26f, -18f, 0.95f);
                _foliage.DrawLeaf(new Vector2(rect.xMax - 3f, rect.center.y + 2f), 22f, 22f, 0.95f);
            }
        }

        /// <summary>Barra superior do HUD: degradê escuro, filete de ouro e sombra projetada.</summary>
        /// <param name="rect">Área da barra.</param>
        public void BarSkin(Rect rect)
        {
            GradientFill(rect, BarTop, BarBottom);
            Fill(new Rect(rect.x, rect.yMax - 3f, rect.width, 3f), Bronze);
            Fill(new Rect(rect.x, rect.yMax - 4f, rect.width, 1f), new Color(Gold.r, Gold.g, Gold.b, 0.45f));
            FadeDown(new Rect(rect.x, rect.yMax, rect.width, 8f), new Color(0f, 0f, 0f, 0.4f));
        }

        /// <summary>Destrói as texturas criadas.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            if (White != null)
            {
                UnityEngine.Object.Destroy(White);
            }

            if (_inputTexture != null)
            {
                UnityEngine.Object.Destroy(_inputTexture);
            }

            if (_gradient != null)
            {
                UnityEngine.Object.Destroy(_gradient);
            }

            _foliage?.Dispose();

            _disposed = true;
        }

        /// <summary>
        /// Converte uma cor em hexadecimal para usar em rich text.
        /// </summary>
        /// <param name="color">Cor.</param>
        /// <returns>Texto como "#RRGGBB".</returns>
        public static string Hex(Color color)
        {
            int r = Mathf.Clamp(Mathf.RoundToInt(color.r * 255f), 0, 255);
            int g = Mathf.Clamp(Mathf.RoundToInt(color.g * 255f), 0, 255);
            int b = Mathf.Clamp(Mathf.RoundToInt(color.b * 255f), 0, 255);
            return $"#{r:X2}{g:X2}{b:X2}";
        }

        /// <summary>Multiplicador das fontes de texto da interface (1 no computador; maior no celular, onde a tela é pequena).</summary>
        public static float FontScale { get; set; } = 1f;

        /// <summary>Aplica <see cref="FontScale"/> a um tamanho de fonte.</summary>
        /// <param name="size">Tamanho base.</param>
        /// <returns>Tamanho ajustado (inteiro).</returns>
        public static int Px(int size) => Mathf.RoundToInt(size * FontScale);

        // Fonte serifada do sistema (Palatino, Georgia...) para títulos e botões; sem ela, cai na fonte padrão.
        private static Font FindSerifFont()
        {
            try
            {
                string[] installed = Font.GetOSInstalledFontNames();
                string[] wanted = { "Palatino Linotype", "Book Antiqua", "Georgia", "Cambria", "Times New Roman", "Noto Serif", "Droid Serif", "serif" };

                foreach (string name in wanted)
                {
                    if (Array.IndexOf(installed, name) >= 0)
                    {
                        return Font.CreateDynamicFontFromOSFont(name, 24);
                    }
                }
            }
            catch (Exception)
            {
                // Plataformas sem fontes do sistema (navegador): usa a fonte padrão.
            }

            return null;
        }

        private static GUIStyle MakeText(int size, Color color, FontStyle fontStyle, TextAnchor alignment, bool scale = true, bool serif = false)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                font = serif && _serifFont != null ? _serifFont : GUI.skin.label.font,
                fontSize = scale ? Px(size) : size,
                fontStyle = fontStyle,
                alignment = alignment,
                wordWrap = true,
                richText = true
            };
            style.normal.textColor = color;
            return style;
        }
    }
}
