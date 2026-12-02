using SovereignOfAshes.Turns;
using UnityEngine;

namespace SovereignOfAshes.Presentation
{
    /// <summary>
    /// Dicas guiadas: uma frase curta, no momento exato em que a mecânica aparece pela primeira vez (invasores,
    /// alquimia, Intervenção, Razão alta). Cada dica aparece uma única vez, sem bloquear o jogo, e pode ser desligada em
    /// Configurações &gt; Interface. É a "divulgação progressiva": a pessoa aprende na hora em que a informação importa.
    /// </summary>
    public sealed partial class SovereignGameView
    {
        private enum GuidedTip
        {
            Invaders = 1,
            Alchemy = 2,
            Intervention = 4,
            Reason = 8
        }

        private const float TipSpacingSeconds = 20f;

        private GuidedTip? _activeTip;
        private float _nextTipTime;
        private Rect _tipRect;

        private static string TipTitle(GuidedTip tip)
        {
            switch (tip)
            {
                case GuidedTip.Invaders: return "Invasores a caminho";
                case GuidedTip.Alchemy: return "Alquimia";
                case GuidedTip.Intervention: return "Intervenção Divina";
                default: return "Cuidado com a Razão";
            }
        }

        private static string TipBody(GuidedTip tip)
        {
            switch (tip)
            {
                case GuidedTip.Invaders:
                    return "Eles vêm dos Ermos (o anel de fora) e andam 1 anel por turno rumo ao Núcleo. As setas mostram o próximo passo. Derrube-os com cartas de ataque.";
                case GuidedTip.Alchemy:
                    return "Cartas Infundir põem conceitos nos setores. Jogue outro conceito por cima para criar estruturas e seres. A tecla G abre o Grimório.";
                case GuidedTip.Intervention:
                    return "Gaste Fé para girar ou congelar um anel (1 vez por turno). Abra o painel Intervenção, ao lado do tabuleiro.";
                default:
                    return "Quando a Razão chega a 10, a civilização vira herege e ataca o Núcleo. Cartas Sermão baixam a Razão.";
            }
        }

        private bool TipsAvailable => _settings.GuidedTips && !TutorialActive && _session != null && _uiScreen == UiScreen.Playing
            && !_showGrimoire && !ShouldShowOffer && _session.Turns.State != TurnState.GameOver && !_gameOverPreview.HasValue;

        private bool TipPending(GuidedTip tip) => (_settings.TipsSeen & (int)tip) == 0;

        // Qual dica faz sentido agora (ou nenhuma).
        private GuidedTip? NextPendingTip()
        {
            int turn = _session.Turns.TurnNumber;

            if (TipPending(GuidedTip.Invaders) && _session.Invaders.Count > 0)
            {
                return GuidedTip.Invaders;
            }

            if (TipPending(GuidedTip.Alchemy) && turn >= 3)
            {
                return GuidedTip.Alchemy;
            }

            if (TipPending(GuidedTip.Intervention) && turn >= 4 && !Hidden(SovereignOfAshes.Session.GameSettings.HideIntervention))
            {
                return GuidedTip.Intervention;
            }

            if (TipPending(GuidedTip.Reason))
            {
                foreach (var civ in _session.Civilizations)
                {
                    if (!civ.IsHeretic && civ.Rationality >= 7)
                    {
                        return GuidedTip.Reason;
                    }
                }
            }

            return null;
        }

        private void DrawGuidedTips(float width, float height)
        {
            _tipRect = Rect.zero;

            if (!TipsAvailable)
            {
                return;
            }

            if (!_activeTip.HasValue)
            {
                if (Time.unscaledTime < _nextTipTime)
                {
                    return;
                }

                _activeTip = NextPendingTip();

                if (!_activeTip.HasValue)
                {
                    return;
                }
            }

            GuidedTip tip = _activeTip.Value;
            const float panelWidth = 680f;
            var content = new GUIContent(TipBody(tip));
            float bodyHeight = BodyStyle.CalcHeight(content, panelWidth - 56f);
            var panel = new Rect((width - panelWidth) * 0.5f, TopBarHeight + 14f, panelWidth, 50f + bodyHeight + 70f);
            var tipAnchor = new Vector2(width * 0.5f, panel.y);
            _tipRect = ScaleAbout(tipAnchor, PartScale(SovereignOfAshes.Session.HudPart.Tips), panel);
            PartScope scope = BeginPart(SovereignOfAshes.Session.HudPart.Tips, tipAnchor);
            _theme.Panel(panel);

            _theme.ShadowText(new Rect(panel.x + 28f, panel.y + 12f, panel.width - 56f, 30f), "DICA  ·  " + TipTitle(tip), _theme.Title, GuiTheme.Gold);
            GUI.Label(new Rect(panel.x + 28f, panel.y + 46f, panel.width - 56f, bodyHeight), content, BodyStyle);

            if (MenuButton(new Rect(panel.xMax - 200f, panel.yMax - 58f, 172f, 44f), "ENTENDI", primary: true))
            {
                DismissTip();
            }

            EndPart(scope);
        }

        private void DismissTip()
        {
            if (_activeTip.HasValue)
            {
                _settings.TipsSeen |= (int)_activeTip.Value;
                SaveSettings();
            }

            _activeTip = null;
            _nextTipTime = Time.unscaledTime + TipSpacingSeconds;
        }

        // Usados só pelo modo de captura automática de telas.
        internal void ForceTipForCapture(int bit) => _activeTip = (GuidedTip)bit;

        internal void DismissTipForCapture()
        {
            _activeTip = null;
        }
    }
}
