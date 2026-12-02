#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading.Tasks;
using SovereignOfAshes.Session;
using UnityEngine;
using UnityEngine.Networking;
using Debug = UnityEngine.Debug;

namespace SovereignOfAshes.Presentation
{
    /// <summary>
    /// Atualização no Windows sem baixar e extrair o zip na mão: o jogo baixa o zip novo, confere o SHA-256, extrai numa
    /// pasta temporária (com proteção contra caminhos fora da pasta) e, quando o jogador confirma, um script curto espera
    /// o jogo fechar, copia os arquivos por cima da pasta do jogo e abre o jogo de novo. Os saves ficam em outra pasta
    /// (AppData), então nada do progresso é tocado.
    /// </summary>
    internal sealed class WindowsUpdateInstaller : UpdateInstaller
    {
        private const string WorkFolderName = "SovereignOfAshes-update";
        private const string LogFileName = "SovereignOfAshes-atualizacao.log";

        private sealed class Prepared
        {
            public string Error;
            public string SourceDir;
        }

        private UpdateManifest _manifest;
        private UpdateAsset _asset;
        private UnityWebRequest _request;
        private UnityWebRequestAsyncOperation _operation;
        private Task<Prepared> _prepare;
        private string _workDir;
        private string _installDir;
        private string _sourceDir;
        private float _quitAt = -1f;

        public override UpdatePlatform? Platform => UpdatePlatform.Windows;

        public override void Begin(UpdateManifest manifest)
        {
            _manifest = manifest;
            _asset = manifest?.AssetFor(UpdatePlatform.Windows);
            DisposeRequest();

            if (_asset == null)
            {
                Fail("Esta versão não tem atualização automática. Use o botão do site.");
                return;
            }

            Message = string.Empty;
            Progress = -1f;
            BytesDone = 0L;
            BytesTotal = _asset.Size;

            try
            {
                _installDir = Path.GetDirectoryName(Application.dataPath);

                if (!CanWriteTo(_installDir))
                {
                    Fail("A pasta do jogo não deixa gravar arquivos (ex.: Arquivos de Programas). Baixe pelo site e extraia em outra pasta.");
                    return;
                }

                _workDir = Path.Combine(Path.GetTempPath(), WorkFolderName);
                DeleteFolder(_workDir);
                Directory.CreateDirectory(_workDir);
                string zipPath = Path.Combine(_workDir, UpdateRules.PackageFileName(UpdatePlatform.Windows, _manifest.Version));

                _request = new UnityWebRequest(_asset.Url, UnityWebRequest.kHttpVerbGET)
                {
                    downloadHandler = new DownloadHandlerFile(zipPath) { removeFileOnAbort = true },
                    timeout = 0
                };
                _operation = _request.SendWebRequest();
                Phase = UpdatePhase.Downloading;
                Debug.Log($"[Update] baixando {_asset.Url} para {zipPath}");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Fail("Não consegui começar a atualização (" + exception.GetType().Name + "). Use o botão do site.");
            }
        }

        public override void Tick()
        {
            switch (Phase)
            {
                case UpdatePhase.Downloading:
                    TickDownload();
                    break;

                case UpdatePhase.Verifying:
                    TickPrepare();
                    break;

                case UpdatePhase.Restarting:
                    if (_quitAt > 0f && Time.realtimeSinceStartup >= _quitAt)
                    {
                        _quitAt = -1f;
                        Debug.Log("[Update] fechando o jogo para trocar os arquivos");
                        Application.Quit();
                    }

                    break;
            }
        }

        public override void Apply()
        {
            if (Phase != UpdatePhase.ReadyToInstall)
            {
                return;
            }

            try
            {
                string helper = Path.Combine(_workDir, "atualizar.cmd");
                File.WriteAllText(helper, UpdateRules.WindowsHelperScript, Encoding.ASCII);
                string log = Path.Combine(Path.GetTempPath(), LogFileName);
                string exeName = Path.GetFileName(Process.GetCurrentProcess().MainModule.FileName);

                var start = new ProcessStartInfo
                {
                    FileName = Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe",
                    Arguments = UpdateRules.WindowsHelperArguments(helper, Process.GetCurrentProcess().Id, _sourceDir, _installDir, exeName, log),
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WorkingDirectory = Path.GetTempPath()
                };

                Process.Start(start);
                Phase = UpdatePhase.Restarting;
                Message = string.Empty;
                _quitAt = Time.realtimeSinceStartup + 1.2f;
                Debug.Log($"[Update] script de troca iniciado ({log})");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Fail("Não consegui iniciar a troca dos arquivos (" + exception.GetType().Name + ").");
            }
        }

        public override void Cancel()
        {
            DisposeRequest();
            DeleteFolder(_workDir);
            _prepare = null;
            base.Cancel();
        }

        public override void CleanLeftovers() => DeleteFolder(Path.Combine(Path.GetTempPath(), WorkFolderName));

        private void TickDownload()
        {
            if (_request == null || _operation == null)
            {
                return;
            }

            BytesDone = (long)_request.downloadedBytes;
            float progress = _request.downloadProgress;
            Progress = progress >= 0f ? Mathf.Clamp01(progress) : -1f;

            if (BytesTotal <= 0L && long.TryParse(_request.GetResponseHeader("Content-Length"), out long length) && length > 0L)
            {
                BytesTotal = length;
            }

            if (!_operation.isDone)
            {
                return;
            }

            if (_request.result != UnityWebRequest.Result.Success)
            {
                string error = _request.error;
                DisposeRequest();
                FailAndClean("O download falhou (" + error + "). Tente de novo ou use o botão do site.");
                return;
            }

            DisposeRequest();
            Progress = 1f;
            Phase = UpdatePhase.Verifying;
            Debug.Log("[Update] download concluído; conferindo o SHA-256 e extraindo");

            string workDir = _workDir;
            string zipPath = Path.Combine(workDir, UpdateRules.PackageFileName(UpdatePlatform.Windows, _manifest.Version));
            string expected = _asset.Sha256;
            string exeName = Path.GetFileName(Process.GetCurrentProcess().MainModule.FileName);
            _prepare = Task.Run(() => Prepare(zipPath, expected, Path.Combine(workDir, "novo"), exeName));
        }

        private void TickPrepare()
        {
            if (_prepare == null || !_prepare.IsCompleted)
            {
                return;
            }

            Task<Prepared> task = _prepare;
            _prepare = null;

            if (task.IsFaulted || task.IsCanceled)
            {
                FailAndClean("Não consegui abrir o arquivo baixado.");
                return;
            }

            if (task.Result.Error != null)
            {
                FailAndClean(task.Result.Error);
                return;
            }

            _sourceDir = task.Result.SourceDir;
            Phase = UpdatePhase.ReadyToInstall;
            Message = string.Empty;
            Debug.Log("[Update] arquivos novos prontos em " + _sourceDir);
        }

        // Roda fora da thread do jogo: confere o hash e extrai o zip sem deixar nenhuma entrada sair da pasta de destino.
        private static Prepared Prepare(string zipPath, string expectedHash, string stagedDir, string exeName)
        {
            try
            {
                string actual = UpdateRules.Sha256OfFile(zipPath);

                if (!UpdateRules.SameHash(expectedHash, actual))
                {
                    return new Prepared { Error = "O arquivo baixado não confere com o publicado (pode ter corrompido no caminho). Tente de novo." };
                }

                Directory.CreateDirectory(stagedDir);

                using (ZipArchive archive = ZipFile.OpenRead(zipPath))
                {
                    foreach (ZipArchiveEntry entry in archive.Entries)
                    {
                        string target = Path.GetFullPath(Path.Combine(stagedDir, entry.FullName));

                        if (!UpdateRules.IsInside(stagedDir, target))
                        {
                            return new Prepared { Error = "O pacote baixado tem um caminho inválido e foi descartado." };
                        }

                        if (entry.FullName.EndsWith("/", StringComparison.Ordinal) || entry.FullName.EndsWith("\\", StringComparison.Ordinal))
                        {
                            Directory.CreateDirectory(target);
                            continue;
                        }

                        Directory.CreateDirectory(Path.GetDirectoryName(target));
                        entry.ExtractToFile(target, true);
                    }
                }

                string source = FindGameFolder(stagedDir, exeName);

                if (source == null)
                {
                    return new Prepared { Error = "O pacote baixado não tem o jogo dentro (" + exeName + ")." };
                }

                return new Prepared { SourceDir = source };
            }
            catch (Exception exception)
            {
                return new Prepared { Error = "Não consegui extrair o pacote (" + exception.GetType().Name + ")." };
            }
        }

        // O zip publicado tem uma pasta "SovereignOfAshes" por fora; aceita também os arquivos soltos na raiz.
        private static string FindGameFolder(string stagedDir, string exeName)
        {
            string dataFolder = Path.GetFileNameWithoutExtension(exeName) + "_Data";

            if (File.Exists(Path.Combine(stagedDir, exeName)) && Directory.Exists(Path.Combine(stagedDir, dataFolder)))
            {
                return stagedDir;
            }

            foreach (string directory in Directory.GetDirectories(stagedDir))
            {
                if (File.Exists(Path.Combine(directory, exeName)) && Directory.Exists(Path.Combine(directory, dataFolder)))
                {
                    return directory;
                }
            }

            return null;
        }

        // Um pacote recusado (hash errado, zip inválido) não fica na pasta temporária ocupando dezenas de MB.
        private void FailAndClean(string message)
        {
            DeleteFolder(_workDir);
            Fail(message);
        }

        private static bool CanWriteTo(string directory)
        {
            try
            {
                string probe = Path.Combine(directory, ".sovereign-write-test");
                File.WriteAllText(probe, "ok");
                File.Delete(probe);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void DeleteFolder(string directory)
        {
            try
            {
                if (!string.IsNullOrEmpty(directory) && Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Update] não consegui apagar " + directory + ": " + exception.Message);
            }
        }

        private void DisposeRequest()
        {
            if (_request != null)
            {
                _request.Dispose();
                _request = null;
                _operation = null;
            }
        }
    }
}
#endif
