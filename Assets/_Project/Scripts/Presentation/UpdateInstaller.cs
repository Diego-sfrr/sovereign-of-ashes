using System;
using SovereignOfAshes.Session;
using UnityEngine;

namespace SovereignOfAshes.Presentation
{
    /// <summary>Em que ponto está a atualização automática do jogo.</summary>
    internal enum UpdatePhase
    {
        /// <summary>Pronta para começar (nada foi feito ainda).</summary>
        Idle,

        /// <summary>Android: o jogador precisa liberar "instalar apps desta fonte" nos ajustes e voltar ao jogo.</summary>
        NeedPermission,

        /// <summary>Baixando o arquivo da versão nova.</summary>
        Downloading,

        /// <summary>Conferindo o SHA-256 do arquivo (e preparando os arquivos, no Windows).</summary>
        Verifying,

        /// <summary>Baixado e conferido: falta o jogador tocar em instalar/reiniciar.</summary>
        ReadyToInstall,

        /// <summary>Android: o instalador do sistema está aberto, esperando a confirmação do jogador.</summary>
        Installing,

        /// <summary>Windows: o jogo vai fechar e abrir de novo sozinho com os arquivos novos.</summary>
        Restarting,

        /// <summary>Algo deu errado; <see cref="UpdateInstaller.Message"/> explica o que foi.</summary>
        Failed
    }

    /// <summary>
    /// Atualiza o jogo instalado sem desinstalar: baixa a versão nova, confere o SHA-256 e a coloca por cima da atual.
    /// Cada sistema tem a sua forma (Android abre o instalador do sistema; Windows troca os arquivos e reabre), mas o
    /// jogo só conversa com esta classe: <see cref="Begin"/> começa, <see cref="Tick"/> roda todo quadro e
    /// <see cref="Apply"/> faz o último passo quando o jogador confirma.
    /// </summary>
    internal abstract class UpdateInstaller
    {
        /// <summary>Etapa atual.</summary>
        public UpdatePhase Phase { get; protected set; } = UpdatePhase.Idle;

        /// <summary>Progresso do download de 0 a 1 (negativo quando o total é desconhecido).</summary>
        public float Progress { get; protected set; } = -1f;

        /// <summary>Bytes já baixados.</summary>
        public long BytesDone { get; protected set; }

        /// <summary>Bytes no total (0 se desconhecido).</summary>
        public long BytesTotal { get; protected set; }

        /// <summary>Texto para o jogador: explicação de uma falha ou instrução do passo atual (pode ser vazio).</summary>
        public string Message { get; protected set; } = string.Empty;

        /// <summary>Sistema em que a atualização automática funciona, ou nulo se este não suporta.</summary>
        public virtual UpdatePlatform? Platform => null;

        /// <summary>Se o manifesto traz um arquivo que este sistema sabe instalar sozinho.</summary>
        /// <param name="manifest">Versão publicada.</param>
        /// <returns>Verdadeiro se dá para atualizar sem sair do jogo.</returns>
        public bool CanUpdate(UpdateManifest manifest) =>
            Platform.HasValue && manifest != null && manifest.AssetFor(Platform.Value) != null;

        /// <summary>Começa (ou recomeça, depois de uma falha) a atualização.</summary>
        /// <param name="manifest">Versão publicada.</param>
        public abstract void Begin(UpdateManifest manifest);

        /// <summary>Último passo, depois que o arquivo foi baixado e conferido: abre o instalador ou reinicia o jogo.</summary>
        public virtual void Apply()
        {
        }

        /// <summary>Chamado todo quadro para acompanhar o download e a conferência.</summary>
        public virtual void Tick()
        {
        }

        /// <summary>O jogo ganhou ou perdeu o foco (no Android, voltar dos ajustes de permissão continua a atualização).</summary>
        /// <param name="focused">Verdadeiro quando o jogo voltou ao primeiro plano.</param>
        public virtual void OnFocus(bool focused)
        {
        }

        /// <summary>Cancela o download em andamento e volta ao começo.</summary>
        public virtual void Cancel()
        {
            Phase = UpdatePhase.Idle;
            Progress = -1f;
            Message = string.Empty;
        }

        /// <summary>Apaga arquivos de atualizações antigas (o APK/zip já instalado) para não ocupar espaço.</summary>
        public virtual void CleanLeftovers()
        {
        }

        /// <summary>Marca a atualização como falha e explica o motivo ao jogador (e no registro do Unity).</summary>
        /// <param name="message">Texto curto em português.</param>
        protected void Fail(string message)
        {
            Phase = UpdatePhase.Failed;
            Message = message;
            Debug.LogWarning("[Update] " + message);
        }

        /// <summary>Cria o instalador do sistema atual (no navegador e no editor, um que só avisa que não atualiza).</summary>
        /// <returns>Instalador pronto para uso.</returns>
        public static UpdateInstaller Create()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return new AndroidUpdateInstaller();
#elif UNITY_STANDALONE_WIN && !UNITY_EDITOR
            return new WindowsUpdateInstaller();
#else
            return new UnsupportedUpdateInstaller();
#endif
        }
    }

    /// <summary>Sistemas sem atualização automática (navegador, editor, Mac, Linux): o aviso só abre a página de download.</summary>
    internal sealed class UnsupportedUpdateInstaller : UpdateInstaller
    {
        public override void Begin(UpdateManifest manifest) => Fail("Este sistema não atualiza sozinho. Use o botão do site.");
    }

    /// <summary>
    /// De onde o jogo lê o <c>version.json</c> e como se testa a atualização sem publicar nada: com
    /// <c>-sovereign-update-url http://127.0.0.1:porta/version.json</c> (Windows) ou o extra
    /// <c>sovereign_update_url</c> da intent (Android) o jogo consulta um servidor do próprio computador. Só aceita
    /// endereços de loopback; qualquer outro valor é ignorado e vale o endereço oficial.
    /// </summary>
    internal static class UpdateChannel
    {
        private const string UrlArg = "-sovereign-update-url";
        private const string AutoArg = "-sovereign-update-auto";
        private const string UrlExtra = "sovereign_update_url";
        private const string AutoExtra = "sovereign_update_auto";

        private static string _manifestUrl;
        private static bool? _autoStart;

        /// <summary>Endereço do version.json (vazio = sem aviso de atualização).</summary>
        public static string ManifestUrl
        {
            get
            {
                if (_manifestUrl == null)
                {
                    string local = ReadOverride();
                    _manifestUrl = UpdateRules.IsLoopbackHttp(local) ? local : SupportInfo.UpdateManifestUrl;
                }

                return _manifestUrl;
            }
        }

        /// <summary>Se o endereço é um servidor de teste do próprio computador.</summary>
        public static bool IsLocalTest => UpdateRules.IsLoopbackHttp(ManifestUrl);

        /// <summary>Teste automático: começa a atualização e confirma o último passo sem ninguém tocar (só com servidor local).</summary>
        public static bool AutoStart
        {
            get
            {
                if (!_autoStart.HasValue)
                {
                    _autoStart = IsLocalTest && ReadAutoFlag();
                }

                return _autoStart.Value;
            }
        }

        private static string ReadOverride()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (AndroidJavaObject intent = activity.Call<AndroidJavaObject>("getIntent"))
                {
                    return intent == null ? null : intent.Call<string>("getStringExtra", UrlExtra);
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Update] não consegui ler os extras da intent: " + exception.Message);
                return null;
            }
#else
            string[] args = Environment.GetCommandLineArgs();

            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], UrlArg, StringComparison.OrdinalIgnoreCase))
                {
                    return args[i + 1];
                }
            }

            return null;
#endif
        }

        private static bool ReadAutoFlag()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (AndroidJavaObject intent = activity.Call<AndroidJavaObject>("getIntent"))
                {
                    return intent != null && intent.Call<bool>("getBooleanExtra", AutoExtra, false);
                }
            }
            catch (Exception)
            {
                return false;
            }
#else
            foreach (string arg in Environment.GetCommandLineArgs())
            {
                if (string.Equals(arg, AutoArg, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
#endif
        }
    }
}
