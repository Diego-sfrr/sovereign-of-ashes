#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.IO;
using System.Threading.Tasks;
using SovereignOfAshes.Session;
using UnityEngine;

namespace SovereignOfAshes.Presentation
{
    /// <summary>
    /// Atualização no Android sem desinstalar. O DownloadManager do sistema baixa o APK novo (continua mesmo se a conexão
    /// cair), o jogo confere o SHA-256 e a identidade do pacote e abre o instalador do Android, que troca o app por cima
    /// do atual: como a assinatura é a mesma, os dados e o progresso do jogador ficam guardados.
    /// </summary>
    internal sealed class AndroidUpdateInstaller : UpdateInstaller
    {
        private const string ApkMime = "application/vnd.android.package-archive";
        private const int FlagGrantReadUri = 0x00000001;
        private const int FlagNewTask = 0x10000000;
        private const float PollInterval = 0.25f;

        private AndroidJavaObject _activity;
        private AndroidJavaObject _downloads;
        private UpdateManifest _manifest;
        private UpdateAsset _asset;
        private long _downloadId = -1L;
        private string _filePath;
        private float _nextPoll;
        private bool _verified;
        private bool _waitingForPermission;
        private Task<string> _hashTask;

        public override UpdatePlatform? Platform => UpdatePlatform.Android;

        public override void Begin(UpdateManifest manifest)
        {
            _manifest = manifest;
            _asset = manifest?.AssetFor(UpdatePlatform.Android);
            _verified = false;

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
                if (!CanInstallPackages())
                {
                    AskForInstallPermission();
                    return;
                }

                StartDownload();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Fail("Não consegui começar a atualização (" + exception.GetType().Name + "). Use o botão do site.");
            }
        }

        public override void Tick()
        {
            if (Phase == UpdatePhase.Downloading && Time.realtimeSinceStartup >= _nextPoll)
            {
                _nextPoll = Time.realtimeSinceStartup + PollInterval;
                PollDownload();
            }
            else if (Phase == UpdatePhase.Verifying)
            {
                CheckHash();
            }
        }

        public override void Apply()
        {
            if (Phase != UpdatePhase.ReadyToInstall && Phase != UpdatePhase.Installing)
            {
                return;
            }

            try
            {
                if (!CanInstallPackages())
                {
                    AskForInstallPermission();
                    return;
                }

                using (AndroidJavaObject uri = Downloads().Call<AndroidJavaObject>("getUriForDownloadedFile", _downloadId))
                {
                    if (uri == null)
                    {
                        Fail("O Android não achou o arquivo baixado. Toque em tentar de novo.");
                        return;
                    }

                    using (var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.VIEW"))
                    {
                        intent.Call<AndroidJavaObject>("setDataAndType", uri, ApkMime).Dispose();
                        intent.Call<AndroidJavaObject>("addFlags", FlagGrantReadUri | FlagNewTask).Dispose();
                        Activity().Call("startActivity", intent);
                    }
                }

                Phase = UpdatePhase.Installing;
                Message = "Confirme a instalação na tela do Android. Seus dados e progresso ficam guardados.";
                Debug.Log("[Update] instalador do Android aberto");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Fail("Não consegui abrir o instalador do Android (" + exception.GetType().Name + ").");
            }
        }

        public override void OnFocus(bool focused)
        {
            if (!focused || Phase != UpdatePhase.NeedPermission || !_waitingForPermission)
            {
                return;
            }

            try
            {
                if (!CanInstallPackages())
                {
                    return;
                }

                _waitingForPermission = false;
                Debug.Log("[Update] permissão para instalar liberada");

                if (_verified)
                {
                    Phase = UpdatePhase.ReadyToInstall;
                    Apply();
                }
                else
                {
                    StartDownload();
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Fail("Não consegui continuar a atualização (" + exception.GetType().Name + ").");
            }
        }

        public override void Cancel()
        {
            try
            {
                if (_downloadId >= 0L)
                {
                    Downloads().Call<int>("remove", new[] { _downloadId });
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Update] não consegui cancelar o download: " + exception.Message);
            }

            _downloadId = -1L;
            _verified = false;
            _waitingForPermission = false;
            base.Cancel();
        }

        public override void CleanLeftovers()
        {
            try
            {
                // Um app comum só enxerga os próprios downloads; apagar todos remove também o arquivo de cada um.
                using (var query = new AndroidJavaObject("android.app.DownloadManager$Query"))
                using (AndroidJavaObject cursor = Downloads().Call<AndroidJavaObject>("query", query))
                {
                    if (cursor == null)
                    {
                        return;
                    }

                    var ids = new System.Collections.Generic.List<long>();
                    int idColumn = cursor.Call<int>("getColumnIndex", "_id");

                    while (cursor.Call<bool>("moveToNext"))
                    {
                        ids.Add(cursor.Call<long>("getLong", idColumn));
                    }

                    cursor.Call("close");

                    if (ids.Count > 0)
                    {
                        Downloads().Call<int>("remove", ids.ToArray());
                        Debug.Log("[Update] " + ids.Count + " download(s) antigo(s) removido(s)");
                    }
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Update] limpeza de downloads antigos falhou: " + exception.Message);
            }
        }

        private AndroidJavaObject Activity()
        {
            if (_activity == null)
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                {
                    _activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                }
            }

            return _activity;
        }

        private AndroidJavaObject Downloads() =>
            _downloads ?? (_downloads = Activity().Call<AndroidJavaObject>("getSystemService", "download"));

        private bool CanInstallPackages()
        {
            using (AndroidJavaObject packageManager = Activity().Call<AndroidJavaObject>("getPackageManager"))
            {
                return packageManager.Call<bool>("canRequestPackageInstalls");
            }
        }

        // O Android só deixa um app instalar outros apps depois que o jogador libera isso numa tela de ajustes.
        private void AskForInstallPermission()
        {
            _waitingForPermission = true;
            Phase = UpdatePhase.NeedPermission;
            Message = "Para atualizar, libere \"Permitir desta fonte\" na tela que abriu e volte para o jogo.";

            using (var intent = new AndroidJavaObject("android.content.Intent", "android.settings.MANAGE_UNKNOWN_APP_SOURCES"))
            using (var uriClass = new AndroidJavaClass("android.net.Uri"))
            using (AndroidJavaObject uri = uriClass.CallStatic<AndroidJavaObject>("parse", "package:" + Application.identifier))
            {
                intent.Call<AndroidJavaObject>("setData", uri).Dispose();
                Activity().Call("startActivity", intent);
            }

            Debug.Log("[Update] pedindo permissão para instalar apps desta fonte");
        }

        private void StartDownload()
        {
            string directory;

            using (AndroidJavaObject folder = Activity().Call<AndroidJavaObject>("getExternalFilesDir", "Download"))
            {
                directory = folder == null ? Application.persistentDataPath : folder.Call<string>("getAbsolutePath");
            }

            string fileName = UpdateRules.PackageFileName(UpdatePlatform.Android, _manifest.Version);
            _filePath = Path.Combine(directory, fileName);

            if (File.Exists(_filePath))
            {
                File.Delete(_filePath); // senão o Android grava como "nome-1.apk"
            }

            using (var uriClass = new AndroidJavaClass("android.net.Uri"))
            using (AndroidJavaObject uri = uriClass.CallStatic<AndroidJavaObject>("parse", _asset.Url))
            using (var request = new AndroidJavaObject("android.app.DownloadManager$Request", uri))
            {
                request.Call<AndroidJavaObject>("setTitle", "Sovereign of Ashes " + _manifest.Version).Dispose();
                request.Call<AndroidJavaObject>("setDescription", "Atualização do jogo").Dispose();
                request.Call<AndroidJavaObject>("setMimeType", ApkMime).Dispose();
                request.Call<AndroidJavaObject>("setNotificationVisibility", 0).Dispose(); // só enquanto baixa
                request.Call<AndroidJavaObject>("setDestinationInExternalFilesDir", Activity(), "Download", fileName).Dispose();
                _downloadId = Downloads().Call<long>("enqueue", request);
            }

            Phase = UpdatePhase.Downloading;
            Message = string.Empty;
            _nextPoll = 0f;
            Debug.Log($"[Update] baixando {_asset.Url} (id {_downloadId}) para {_filePath}");
        }

        private void PollDownload()
        {
            try
            {
                using (var query = new AndroidJavaObject("android.app.DownloadManager$Query"))
                {
                    query.Call<AndroidJavaObject>("setFilterById", new[] { _downloadId }).Dispose();

                    using (AndroidJavaObject cursor = Downloads().Call<AndroidJavaObject>("query", query))
                    {
                        if (cursor == null || !cursor.Call<bool>("moveToFirst"))
                        {
                            Fail("O download foi cancelado.");
                            return;
                        }

                        int status = ReadInt(cursor, "status");
                        long done = ReadLong(cursor, "bytes_so_far");
                        long total = ReadLong(cursor, "total_size");
                        int reason = ReadInt(cursor, "reason");
                        cursor.Call("close");
                        OnDownloadStatus(status, done, total, reason);
                    }
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Fail("Não consegui acompanhar o download (" + exception.GetType().Name + ").");
            }
        }

        private void OnDownloadStatus(int status, long done, long total, int reason)
        {
            BytesDone = Math.Max(0L, done);

            if (total > 0L)
            {
                BytesTotal = total;
            }

            Progress = BytesTotal > 0L ? Mathf.Clamp01(BytesDone / (float)BytesTotal) : -1f;

            switch (status)
            {
                case 8: // STATUS_SUCCESSFUL
                    Phase = UpdatePhase.Verifying;
                    Progress = 1f;
                    Message = string.Empty;
                    string path = _filePath;
                    _hashTask = Task.Run(() => UpdateRules.Sha256OfFile(path));
                    Debug.Log($"[Update] download concluído ({UpdateRules.FormatSize(BytesDone)}); conferindo o SHA-256");
                    break;

                case 16: // STATUS_FAILED
                    Debug.LogWarning($"[Update] download falhou (motivo {reason})");
                    Fail(DescribeFailure(reason));
                    break;

                case 4: // STATUS_PAUSED
                    Message = "Sem conexão com a internet. O download continua assim que ela voltar.";
                    break;

                default:
                    Message = string.Empty;
                    break;
            }
        }

        private void CheckHash()
        {
            if (_hashTask == null || !_hashTask.IsCompleted)
            {
                return;
            }

            Task<string> task = _hashTask;
            _hashTask = null;

            if (task.IsFaulted || task.IsCanceled)
            {
                Fail("Não consegui ler o arquivo baixado.");
                return;
            }

            if (!UpdateRules.SameHash(_asset.Sha256, task.Result))
            {
                Debug.LogWarning($"[Update] SHA-256 diferente: esperado {_asset.Sha256}, veio {task.Result}");
                DeleteDownload();
                Fail("O arquivo baixado não confere com o publicado (pode ter corrompido no caminho). Tente de novo.");
                return;
            }

            string problem = CheckPackage();

            if (problem != null)
            {
                DeleteDownload();
                Fail(problem);
                return;
            }

            _verified = true;
            Phase = UpdatePhase.ReadyToInstall;
            Message = string.Empty;
            Debug.Log("[Update] arquivo conferido; pronto para instalar");
        }

        // O Android recusa APK de outro app ou de outra assinatura, mas a mensagem dele é vaga: confere antes.
        private string CheckPackage()
        {
            using (AndroidJavaObject packageManager = Activity().Call<AndroidJavaObject>("getPackageManager"))
            using (AndroidJavaObject info = packageManager.Call<AndroidJavaObject>("getPackageArchiveInfo", _filePath, 0))
            {
                if (info == null)
                {
                    return "O arquivo baixado não é um app Android válido.";
                }

                string package = info.Get<string>("packageName");
                string version = info.Get<string>("versionName");
                Debug.Log($"[Update] pacote baixado: {package} {version} (instalado: {Application.identifier} {Application.version})");

                if (!string.Equals(package, Application.identifier, StringComparison.Ordinal))
                {
                    return "O arquivo baixado é de outro aplicativo.";
                }

                if (!GameVersion.IsNewer(Application.version, version))
                {
                    return "O arquivo baixado não é mais novo que o jogo instalado.";
                }

                return null;
            }
        }

        private void DeleteDownload()
        {
            try
            {
                if (_downloadId >= 0L)
                {
                    Downloads().Call<int>("remove", new[] { _downloadId });
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Update] não consegui apagar o download: " + exception.Message);
            }

            _downloadId = -1L;
        }

        private static int ReadInt(AndroidJavaObject cursor, string column) =>
            cursor.Call<int>("getInt", cursor.Call<int>("getColumnIndex", column));

        private static long ReadLong(AndroidJavaObject cursor, string column) =>
            cursor.Call<long>("getLong", cursor.Call<int>("getColumnIndex", column));

        private static string DescribeFailure(int reason)
        {
            switch (reason)
            {
                case 1001: return "Não consegui gravar o arquivo no celular.";
                case 1004: return "A conexão caiu durante o download. Tente de novo.";
                case 1005: return "O link da atualização redireciona demais. Use o botão do site.";
                case 1006: return "Sem espaço no celular para baixar a atualização.";
                case 1007: return "O celular está sem armazenamento disponível.";
                case 1008:
                case 1009: return "O download não pôde continuar. Tente de novo.";
            }

            if (reason >= 400 && reason < 600)
            {
                return $"O servidor respondeu com erro {reason}. O link da atualização pode ter mudado; use o botão do site.";
            }

            return $"O download falhou (código {reason}). Tente de novo ou use o botão do site.";
        }
    }
}
#endif
