using System.Collections;
using SovereignOfAshes.Session;
using UnityEngine;
using UnityEngine.Networking;

namespace SovereignOfAshes.Presentation
{
    /// <summary>
    /// Avisa no menu quando existe uma versão mais nova do jogo e, no Android e no Windows, atualiza por cima do jogo
    /// instalado (sem desinstalar e sem perder o progresso). Lê um <c>version.json</c> público (uma única requisição curta
    /// ao abrir o jogo, sem enviar nada do jogador); se estiver offline ou o endereço não estiver configurado, não
    /// acontece nada. Sem link direto no manifesto (ou em sistemas sem atualização automática) o botão abre a página.
    /// </summary>
    public sealed partial class SovereignGameView
    {
        private enum UpdateAction
        {
            None,
            Start,
            Site,
            Install,
            Cancel
        }

        private UpdateManifest _update;
        private UpdateInstaller _installer;
        private bool _updateAutoStarted;
        private GUIStyle _updateText;
        private GUIStyle _updateTextSource;

        private IEnumerator CheckForUpdate()
        {
            // Navegador (WebGL) e Editor não se atualizam: a página/o projeto já é a versão atual (e o navegador bloquearia a
            // consulta ao GitHub por CORS, deixando só um erro no console).
            if (_captureMode || Application.isEditor || Application.platform == RuntimePlatform.WebGLPlayer)
            {
                yield break;
            }

            // Apaga o APK/zip de uma atualização que já foi instalada (ou que falhou), mesmo sem endereço de atualização:
            // sem isso o jogo novo, aberto pelo instalador, deixaria dezenas de MB no celular/PC.
            UpdateInstaller installer = UpdateInstaller.Create();
            installer.CleanLeftovers();

            string manifestUrl = UpdateChannel.ManifestUrl;

            if (string.IsNullOrWhiteSpace(manifestUrl))
            {
                yield break;
            }

            using (UnityWebRequest request = UnityWebRequest.Get(manifestUrl))
            {
                request.timeout = 6;
                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.Log("[Update] sem resposta do endereço de atualização: " + request.error);
                    yield break;
                }

                if (UpdateManifest.TryParse(request.downloadHandler.text, UpdateChannel.IsLocalTest, out UpdateManifest manifest) &&
                    GameVersion.IsNewer(Application.version, manifest.Version))
                {
                    _update = manifest;
                    _installer = installer;
                    Debug.Log($"[Update] versão {manifest.Version} disponível (instalada: {Application.version}); atualização automática: {installer.CanUpdate(manifest)}");
                }
            }
        }

        // Todo quadro: acompanha o download e, no modo de teste automático, confirma cada passo sozinho.
        private void TickUpdate()
        {
            if (_installer == null || _update == null)
            {
                return;
            }

            _installer.Tick();

            if (!UpdateChannel.AutoStart)
            {
                return;
            }

            if (!_updateAutoStarted && _installer.Phase == UpdatePhase.Idle && _installer.CanUpdate(_update))
            {
                _updateAutoStarted = true;
                Debug.Log("[Update] teste automático: iniciando a atualização");
                _installer.Begin(_update);
            }
            else if (_installer.Phase == UpdatePhase.ReadyToInstall)
            {
                Debug.Log("[Update] teste automático: confirmando a instalação");
                _installer.Apply();
            }
        }

        // Voltar dos ajustes do Android (permissão de instalar) continua a atualização de onde parou.
        private void OnApplicationFocus(bool focused) => _installer?.OnFocus(focused);

        private GUIStyle UpdateTextStyle()
        {
            GUIStyle small = _theme.Small;

            if (_updateText == null || _updateTextSource != small || _updateText.fontSize != small.fontSize)
            {
                _updateTextSource = small;
                _updateText = new GUIStyle(small) { wordWrap = true, alignment = TextAnchor.MiddleLeft, fontSize = Mathf.RoundToInt(small.fontSize * 1.25f) };
            }

            return _updateText;
        }

        /// <summary>Faixa no alto do menu: "nova versão disponível" com os botões de atualizar, cancelar e baixar pelo site.</summary>
        private void DrawUpdateBanner(float width)
        {
            if (_update == null)
            {
                return;
            }

            bool direct = _installer != null && _installer.CanUpdate(_update);
            UpdatePhase phase = direct ? _installer.Phase : UpdatePhase.Idle;
            string notes = string.IsNullOrEmpty(_update.Notes) ? string.Empty : "  ·  " + _update.Notes;
            string text = $"Nova versão {_update.Version} disponível!{notes}";
            Color color = GuiTheme.Gold;
            string primary = direct ? "ATUALIZAR AGORA" : "BAIXAR";
            UpdateAction primaryAction = direct ? UpdateAction.Start : UpdateAction.Site;
            string secondary = direct ? "SITE" : null;
            UpdateAction secondaryAction = UpdateAction.Site;
            bool showBar = false;

            switch (phase)
            {
                case UpdatePhase.NeedPermission:
                    text = _installer.Message;
                    primary = "ABRIR AJUSTE";
                    secondary = "CANCELAR";
                    secondaryAction = UpdateAction.Cancel;
                    break;

                case UpdatePhase.Downloading:
                    text = string.IsNullOrEmpty(_installer.Message)
                        ? $"Baixando a versão {_update.Version}…  {DownloadPercent()}  ·  {UpdateRules.FormatProgress(_installer.BytesDone, _installer.BytesTotal)}"
                        : _installer.Message;
                    primary = null;
                    secondary = "CANCELAR";
                    secondaryAction = UpdateAction.Cancel;
                    showBar = true;
                    break;

                case UpdatePhase.Verifying:
                    text = "Conferindo o arquivo baixado…";
                    primary = null;
                    secondary = null;
                    showBar = true;
                    break;

                case UpdatePhase.ReadyToInstall:
                    text = _installer.Platform == UpdatePlatform.Windows
                        ? $"Versão {_update.Version} pronta! O jogo fecha e abre de novo sozinho; seu progresso fica guardado."
                        : $"Versão {_update.Version} baixada e conferida! Seu progresso fica guardado.";
                    primary = _installer.Platform == UpdatePlatform.Windows ? "REINICIAR E ATUALIZAR" : "INSTALAR AGORA";
                    primaryAction = UpdateAction.Install;
                    secondary = null;
                    break;

                case UpdatePhase.Installing:
                    text = _installer.Message;
                    primary = "INSTALAR DE NOVO";
                    primaryAction = UpdateAction.Install;
                    secondary = null;
                    break;

                case UpdatePhase.Restarting:
                    text = "Atualizando… o jogo vai abrir de novo sozinho.";
                    primary = null;
                    secondary = null;
                    showBar = true;
                    break;

                case UpdatePhase.Failed:
                    text = _installer.Message;
                    color = GuiTheme.Bad;
                    primary = "TENTAR DE NOVO";
                    break;
            }

            float barWidth = Mathf.Min(980f, width - 40f);
            var bar = new Rect((width - barWidth) * 0.5f, 14f, barWidth, 64f);
            _theme.Panel(bar);
            float right = bar.xMax - 20f;
            var primaryRect = new Rect();
            var secondaryRect = new Rect();

            if (primary != null)
            {
                float buttonWidth = Mathf.Clamp(50f + primary.Length * 15f, 200f, 360f);
                primaryRect = new Rect(right - buttonWidth, bar.y + 9f, buttonWidth, 46f);
                right = primaryRect.x - 10f;
            }

            if (secondary != null)
            {
                float buttonWidth = Mathf.Clamp(40f + secondary.Length * 14f, 130f, 210f);
                secondaryRect = new Rect(right - buttonWidth, bar.y + 9f, buttonWidth, 46f);
                right = secondaryRect.x - 10f;
            }

            var textRect = new Rect(bar.x + 20f, bar.y + 4f, right - bar.x - 28f, showBar ? 42f : bar.height - 8f);
            _theme.ShadowText(textRect, text, UpdateTextStyle(), color);

            if (showBar)
            {
                DrawUpdateProgress(new Rect(textRect.x, bar.yMax - 17f, textRect.width, 6f), _installer.Progress);
            }

            UpdateAction clicked = UpdateAction.None;

            if (primary != null && MenuButton(primaryRect, primary, primary: true))
            {
                clicked = primaryAction;
            }

            if (secondary != null && MenuButton(secondaryRect, secondary))
            {
                clicked = secondaryAction;
            }

            RunUpdateAction(clicked);
        }

        private string DownloadPercent() =>
            _installer.Progress < 0f ? string.Empty : Mathf.RoundToInt(_installer.Progress * 100f) + "%";

        private void DrawUpdateProgress(Rect track, float progress)
        {
            _theme.Fill(track, GuiTheme.Alpha(Color.black, 0.55f));

            if (progress >= 0f)
            {
                _theme.Fill(new Rect(track.x, track.y, track.width * Mathf.Clamp01(progress), track.height), GuiTheme.Gold);
                return;
            }

            // Total desconhecido: um trecho que anda de um lado para o outro.
            float block = track.width * 0.25f;
            float travel = Mathf.PingPong(Time.unscaledTime * 0.9f, 1f) * (track.width - block);
            _theme.Fill(new Rect(track.x + travel, track.y, block, track.height), GuiTheme.Gold);
        }

        private void RunUpdateAction(UpdateAction action)
        {
            switch (action)
            {
                case UpdateAction.Start:
                    _installer.Begin(_update);
                    break;

                case UpdateAction.Site:
                    Application.OpenURL(_update.Url);
                    break;

                case UpdateAction.Install:
                    _installer.Apply();
                    break;

                case UpdateAction.Cancel:
                    _installer.Cancel();
                    break;
            }
        }

        // Só para o modo de captura de telas: mostra a faixa de atualização em cada etapa, sem baixar nada.
        internal void ShowUpdateForCapture(string state)
        {
            const string Hash = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
            string json = "{\"version\":\"0.5.0\",\"url\":\"https://example.com/sovereign\",\"notes\":\"Telas ajustáveis e anéis temáticos\"," +
                          "\"apkUrl\":\"https://example.com/a.apk\",\"apkSha256\":\"" + Hash + "\",\"apkSize\":32200000}";
            UpdateManifest.TryParse(json, out _update);
            _installer = new PreviewUpdateInstaller(state);
            ShowScreenForCapture("menu");
        }

        internal void ClearUpdateForCapture()
        {
            _update = null;
            _installer = null;
        }

        private sealed class PreviewUpdateInstaller : UpdateInstaller
        {
            public PreviewUpdateInstaller(string state)
            {
                BytesTotal = 32200000L;

                switch (state)
                {
                    case "permission":
                        Phase = UpdatePhase.NeedPermission;
                        Message = "Para atualizar, libere \"Permitir desta fonte\" na tela que abriu e volte para o jogo.";
                        break;
                    case "downloading":
                        Phase = UpdatePhase.Downloading;
                        Progress = 0.43f;
                        BytesDone = 13800000L;
                        break;
                    case "ready":
                        Phase = UpdatePhase.ReadyToInstall;
                        break;
                    case "failed":
                        Phase = UpdatePhase.Failed;
                        Message = "O arquivo baixado não confere com o publicado (pode ter corrompido no caminho). Tente de novo.";
                        break;
                    default:
                        Phase = UpdatePhase.Idle;
                        break;
                }
            }

            public override UpdatePlatform? Platform => UpdatePlatform.Android;

            public override void Begin(UpdateManifest manifest)
            {
            }
        }
    }
}
