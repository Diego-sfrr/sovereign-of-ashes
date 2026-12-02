using System.IO;
using SovereignOfAshes.Presentation;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SovereignOfAshes.EditorTools
{
    /// <summary>
    /// Ferramentas de editor: cria a cena jogável e gera o executável do Windows.
    /// Disponível no menu "Sovereign of Ashes" e por linha de comando (<c>-executeMethod</c>).
    /// </summary>
    public static class SovereignSetup
    {
        /// <summary>Caminho da cena principal.</summary>
        public const string ScenePath = "Assets/Scenes/Main.unity";

        /// <summary>Caminho do executável gerado (relativo à pasta do projeto).</summary>
        public const string WindowsBuildPath = "Builds/Windows/SovereignOfAshes.exe";

        /// <summary>
        /// Cria (ou recria) a cena principal com a câmera e o jogo, e a registra no Build Settings.
        /// </summary>
        [MenuItem("Sovereign of Ashes/Criar cena de jogo")]
        public static void CreateMainScene()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.AddComponent<Camera>();

            var game = new GameObject("Sovereign of Ashes");
            game.AddComponent<SovereignGameView>(); // o SovereignBootstrapper vem junto (RequireComponent)

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"[Sovereign] Cena criada em {ScenePath}. Aperte Play para jogar.");
        }

        /// <summary>
        /// Gera o executável do Windows (64 bits) em <see cref="WindowsBuildPath"/>.
        /// </summary>
        [MenuItem("Sovereign of Ashes/Gerar executável do Windows")]
        public static void BuildWindows()
        {
            using (new BuildScope())
            {
                BuildWindowsCore();
            }
        }

        private static void BuildWindowsCore()
        {
            if (!File.Exists(ScenePath))
            {
                CreateMainScene();
            }

            PlayerSettings.companyName = "Diego";
            PlayerSettings.productName = "Sovereign of Ashes";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true; // o jogo continua animando mesmo sem foco (e o modo de captura funciona)
            ApplyFastStartupSettings();

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = ArgValue(OutputArg) ?? WindowsBuildPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);

            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[Sovereign] Executável gerado em {WindowsBuildPath} ({report.summary.totalSize / (1024 * 1024)} MB).");
                return;
            }

            Debug.LogError($"[Sovereign] Falha ao gerar o executável: {report.summary.result}.");

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Pasta da versão de navegador (WebGL), relativa à pasta do projeto.</summary>
        public const string WebBuildPath = "Builds/WebGL";

        /// <summary>
        /// Gera a versão de navegador (WebGL), que roda em computador e celular (Android e iPhone) sem instalar nada.
        /// Usa compressão Brotli com plano B no próprio carregador, então funciona em qualquer hospedagem estática.
        /// </summary>
        [MenuItem("Sovereign of Ashes/Gerar versão para navegador (WebGL)")]
        public static void BuildWebGL()
        {
            if (!File.Exists(ScenePath))
            {
                CreateMainScene();
            }

            PlayerSettings.companyName = "Diego";
            PlayerSettings.productName = "Sovereign of Ashes";
            PlayerSettings.runInBackground = true;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.template = "PROJECT:Sovereign";

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = WebBuildPath,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);

            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[Sovereign] Versão web gerada em {WebBuildPath} ({report.summary.totalSize / (1024 * 1024)} MB).");
                return;
            }

            Debug.LogError($"[Sovereign] Falha ao gerar a versão web: {report.summary.result}.");

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Pasta onde a música do jogo é exportada em WAV (para trailers e divulgação).</summary>
        public const string MusicExportPath = "Builds/Trailer";

        /// <summary>
        /// Exporta os temas sintetizados do jogo (menu e batalha) como WAV de 16 bits, para usar em vídeos.
        /// </summary>
        [MenuItem("Sovereign of Ashes/Exportar música em WAV")]
        public static void ExportMusic()
        {
            Directory.CreateDirectory(MusicExportPath);

            foreach (SovereignOfAshes.Audio.MusicId id in new[] { SovereignOfAshes.Audio.MusicId.Menu, SovereignOfAshes.Audio.MusicId.Battle })
            {
                float[] samples = SovereignOfAshes.Audio.MusicCatalog.Render(id);
                string path = Path.Combine(MusicExportPath, id.ToString().ToLowerInvariant() + ".wav");

                using (var stream = new FileStream(path, FileMode.Create))
                using (var writer = new BinaryWriter(stream))
                {
                    int rate = SovereignOfAshes.Audio.AudioSynth.SampleRate;
                    int bytes = samples.Length * 2;
                    writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                    writer.Write(36 + bytes);
                    writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                    writer.Write(16);
                    writer.Write((short)1);
                    writer.Write((short)1);
                    writer.Write(rate);
                    writer.Write(rate * 2);
                    writer.Write((short)2);
                    writer.Write((short)16);
                    writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                    writer.Write(bytes);

                    foreach (float sample in samples)
                    {
                        writer.Write((short)(Mathf.Clamp(sample, -1f, 1f) * 32767f));
                    }
                }

                Debug.Log($"[Sovereign] Música exportada: {path} ({samples.Length / (float)SovereignOfAshes.Audio.AudioSynth.SampleRate:F0} s)");
            }
        }

        /// <summary>Arquivo APK gerado para Android (relativo à pasta do projeto).</summary>
        public const string AndroidBuildPath = "Builds/Android/SovereignOfAshes.apk";

        /// <summary>
        /// Gera o APK para Android (instalação direta, sem loja): somente horizontal, 64 bits (ARM64) e IL2CPP.
        /// Precisa do módulo "Android Build Support" (com SDK/NDK e JDK) instalado no Unity Hub.
        /// </summary>
        [MenuItem("Sovereign of Ashes/Gerar APK para Android")]
        public static void BuildAndroid()
        {
            using (new BuildScope())
            {
                BuildAndroidCore();
            }
        }

        private static void BuildAndroidCore()
        {
            if (!File.Exists(ScenePath))
            {
                CreateMainScene();
            }

            PlayerSettings.companyName = "Diego";
            PlayerSettings.productName = "Sovereign of Ashes";
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.diego.sovereignofashes");
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.runInBackground = false;
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;

            // O Android só aceita trocar um app por cima do outro se o número de versão (versionCode) não diminuir e a
            // assinatura for a mesma (a chave de depuração padrão desta máquina, que não pode ser trocada). Por isso o
            // número sobe a cada APK gerado: quem já tem o jogo instala o novo por cima, sem desinstalar e sem perder dados.
            PlayerSettings.Android.bundleVersionCode += 1;
            AssetDatabase.SaveAssets();
            Debug.Log($"[Sovereign] APK versão {PlayerSettings.bundleVersion}, versionCode {PlayerSettings.Android.bundleVersionCode}, " +
                      $"chave de assinatura: {(PlayerSettings.Android.useCustomKeystore ? "personalizada" : "padrão de depuração desta máquina")}.");

            string output = ArgValue(OutputArg) ?? AndroidBuildPath;
            Directory.CreateDirectory(Path.GetDirectoryName(output));

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);

            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[Sovereign] APK gerado em {AndroidBuildPath} ({report.summary.totalSize / (1024 * 1024)} MB).");
                return;
            }

            Debug.LogError($"[Sovereign] Falha ao gerar o APK: {report.summary.result}.");

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
        }

        /// <summary>
        /// Ajustes que encurtam a abertura do jogo: sem tela de splash do Unity e com Direct3D 11 (a inicialização do
        /// Direct3D 12 é bem mais lenta e este jogo 2D não usa nada que dependa dela).
        /// </summary>
        private static void ApplyFastStartupSettings()
        {
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { UnityEngine.Rendering.GraphicsDeviceType.Direct3D11 });
        }

        private const string OutputArg = "-sovereign-out";
        private const string VersionArg = "-sovereign-version";
        private const string TestUpdaterArg = "-sovereign-test-updater";

        private static string ArgValue(string name)
        {
            string[] args = System.Environment.GetCommandLineArgs();

            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == name && !string.IsNullOrWhiteSpace(args[i + 1]))
                {
                    return args[i + 1];
                }
            }

            return null;
        }

        private static bool HasArg(string name) => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), name) >= 0;

        /// <summary>
        /// Opções só desta geração de build, desfeitas no fim para não mexer no projeto:
        /// <c>-sovereign-version X</c> troca o número da versão (para gerar um "pacote novo" de teste) e
        /// <c>-sovereign-test-updater</c> libera download por http (só para testar a atualização com um servidor do próprio
        /// computador). Sem o parâmetro, o jogo sai com http bloqueado, como deve ser para os jogadores.
        /// </summary>
        private sealed class BuildScope : System.IDisposable
        {
            private readonly string _version;
            private readonly InsecureHttpOption _insecureHttp;

            public BuildScope()
            {
                _version = PlayerSettings.bundleVersion;
                _insecureHttp = PlayerSettings.insecureHttpOption;

                string version = ArgValue(VersionArg);

                if (!string.IsNullOrEmpty(version))
                {
                    PlayerSettings.bundleVersion = version;
                }

                bool test = HasArg(TestUpdaterArg);
                PlayerSettings.insecureHttpOption = test ? InsecureHttpOption.AlwaysAllowed : InsecureHttpOption.NotAllowed;

                if (test)
                {
                    Debug.Log("[Sovereign] Build de TESTE do atualizador: download por http liberado (não distribuir).");
                }
            }

            public void Dispose()
            {
                PlayerSettings.bundleVersion = _version;
                PlayerSettings.insecureHttpOption = _insecureHttp;
                AssetDatabase.SaveAssets();
            }
        }

        /// <summary>
        /// Linha de comando: cria a cena e gera o executável.
        /// </summary>
        public static void CreateSceneAndBuild()
        {
            CreateMainScene();
            BuildWindows();
        }
    }
}
