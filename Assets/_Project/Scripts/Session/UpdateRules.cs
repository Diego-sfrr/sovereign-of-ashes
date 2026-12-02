using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace SovereignOfAshes.Session
{
    /// <summary>
    /// Regras puras da atualização automática: quais links são aceitos, conferência do SHA-256, textos de tamanho e o
    /// script que troca os arquivos do jogo no Windows. Fica separado da parte que fala com o sistema (Android/Windows)
    /// para poder ser testado sem abrir o jogo.
    /// </summary>
    public static class UpdateRules
    {
        /// <summary>Se o texto é um link https absoluto.</summary>
        /// <param name="url">Link a testar.</param>
        /// <returns>Verdadeiro para https.</returns>
        public static bool IsHttps(string url) =>
            Uri.TryCreate(url, UriKind.Absolute, out Uri uri) && uri.Scheme == Uri.UriSchemeHttps && !string.IsNullOrEmpty(uri.Host);

        /// <summary>Se o texto é um link http que aponta para o próprio computador (127.0.0.1, localhost ou ::1).</summary>
        /// <param name="url">Link a testar.</param>
        /// <returns>Verdadeiro para http de loopback.</returns>
        public static bool IsLoopbackHttp(string url) =>
            Uri.TryCreate(url, UriKind.Absolute, out Uri uri) && uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback;

        /// <summary>Se o link pode ser aberto/baixado: https sempre; http só do próprio computador e quando permitido.</summary>
        /// <param name="url">Link a testar.</param>
        /// <param name="allowLoopbackHttp">Aceita http de loopback (testes locais).</param>
        /// <returns>Verdadeiro se for aceito.</returns>
        public static bool IsAllowedLink(string url, bool allowLoopbackHttp) =>
            !string.IsNullOrEmpty(url) && (IsHttps(url) || (allowLoopbackHttp && IsLoopbackHttp(url)));

        /// <summary>Se o texto é um SHA-256 em hexadecimal (exatamente 64 caracteres 0-9 a-f).</summary>
        /// <param name="text">Texto a testar.</param>
        /// <returns>Verdadeiro se for um SHA-256 válido.</returns>
        public static bool IsSha256Hex(string text) => !string.IsNullOrEmpty(text) && Regex.IsMatch(text, "^[0-9a-fA-F]{64}$");

        /// <summary>SHA-256 de um fluxo, em hexadecimal minúsculo.</summary>
        /// <param name="stream">Conteúdo (lido até o fim).</param>
        /// <returns>Os 64 caracteres do hash.</returns>
        public static string Sha256Hex(Stream stream)
        {
            using (SHA256 sha = SHA256.Create())
            {
                return ToHex(sha.ComputeHash(stream));
            }
        }

        /// <summary>SHA-256 de um arquivo, em hexadecimal minúsculo.</summary>
        /// <param name="path">Caminho do arquivo.</param>
        /// <returns>Os 64 caracteres do hash.</returns>
        public static string Sha256OfFile(string path)
        {
            using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16))
            {
                return Sha256Hex(stream);
            }
        }

        /// <summary>SHA-256 de uma sequência de bytes, em hexadecimal minúsculo.</summary>
        /// <param name="bytes">Conteúdo.</param>
        /// <returns>Os 64 caracteres do hash.</returns>
        public static string Sha256Hex(byte[] bytes)
        {
            using (SHA256 sha = SHA256.Create())
            {
                return ToHex(sha.ComputeHash(bytes ?? Array.Empty<byte>()));
            }
        }

        /// <summary>Compara dois SHA-256 ignorando maiúsculas e espaços nas pontas.</summary>
        /// <param name="expected">Valor esperado (do manifesto).</param>
        /// <param name="actual">Valor calculado do arquivo baixado.</param>
        /// <returns>Verdadeiro se forem o mesmo hash.</returns>
        public static bool SameHash(string expected, string actual) =>
            IsSha256Hex(expected?.Trim()) && IsSha256Hex(actual?.Trim()) &&
            string.Equals(expected.Trim(), actual.Trim(), StringComparison.OrdinalIgnoreCase);

        /// <summary>Tamanho legível em português: <c>30,7 MB</c> ou <c>512 KB</c>.</summary>
        /// <param name="bytes">Tamanho em bytes.</param>
        /// <returns>Texto curto.</returns>
        public static string FormatSize(long bytes)
        {
            if (bytes < 0)
            {
                bytes = 0;
            }

            if (bytes >= 1024L * 1024L)
            {
                return Megabytes(bytes) + " MB";
            }

            return ((bytes + 1023L) / 1024L).ToString(CultureInfo.InvariantCulture) + " KB";
        }

        /// <summary>Progresso legível: <c>13,8 de 30,7 MB</c> (ou só o que já veio, se o total é desconhecido).</summary>
        /// <param name="done">Bytes já baixados.</param>
        /// <param name="total">Bytes no total (0 ou menos se desconhecido).</param>
        /// <returns>Texto curto.</returns>
        public static string FormatProgress(long done, long total)
        {
            if (total <= 0)
            {
                return FormatSize(done);
            }

            if (total >= 1024L * 1024L)
            {
                return Megabytes(Math.Min(done, total)) + " de " + FormatSize(total);
            }

            return FormatSize(Math.Min(done, total)) + " de " + FormatSize(total);
        }

        /// <summary>Nome do arquivo baixado: <c>SovereignOfAshes-0.4.0.apk</c> (a versão só leva números e pontos).</summary>
        /// <param name="platform">Sistema do jogador.</param>
        /// <param name="version">Versão do jogo.</param>
        /// <returns>Nome simples, sem pasta.</returns>
        public static string PackageFileName(UpdatePlatform platform, string version)
        {
            string safe = Regex.Replace(version ?? string.Empty, @"[^0-9.]", string.Empty);
            return "SovereignOfAshes-" + (safe.Length == 0 ? "novo" : safe) + (platform == UpdatePlatform.Android ? ".apk" : ".zip");
        }

        /// <summary>
        /// Se <paramref name="path"/> fica dentro da pasta <paramref name="root"/> (proteção contra entradas de zip com
        /// <c>..</c> que tentariam gravar fora da pasta de destino).
        /// </summary>
        /// <param name="root">Pasta de destino.</param>
        /// <param name="path">Caminho final do arquivo.</param>
        /// <returns>Verdadeiro se estiver dentro.</returns>
        public static bool IsInside(string root, string path)
        {
            if (string.IsNullOrEmpty(root) || string.IsNullOrEmpty(path))
            {
                return false;
            }

            string fullRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string fullPath = Path.GetFullPath(path);
            return fullPath.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Script do Windows (somente ASCII, porque o cmd lê o arquivo na página de código do sistema) que espera o jogo
        /// fechar, copia os arquivos novos por cima da pasta do jogo e abre o jogo de novo. Os caminhos chegam como
        /// argumentos (<see cref="WindowsHelperArguments"/>), então acentos e espaços não são problema.
        /// </summary>
        public const string WindowsHelperScript =
            "@echo off\r\n" +
            "rem Atualizador do Sovereign of Ashes: espera o jogo fechar, copia os arquivos novos e abre o jogo de novo.\r\n" +
            "set \"PID=%~1\"\r\n" +
            "set \"SRC=%~2\"\r\n" +
            "set \"DST=%~3\"\r\n" +
            "set \"EXE=%~4\"\r\n" +
            "set \"LOG=%~5\"\r\n" +
            "echo [%date% %time%] aguardando o jogo fechar (PID %PID%) >> \"%LOG%\"\r\n" +
            "set /a TRIES=0\r\n" +
            ":espera\r\n" +
            "tasklist /FI \"PID eq %PID%\" /FO CSV /NH 2>nul | find \"\"\"%PID%\"\"\" >nul\r\n" +
            "if errorlevel 1 goto copia\r\n" +
            "set /a TRIES+=1\r\n" +
            "if %TRIES% GEQ 90 goto copia\r\n" +
            "ping -n 2 127.0.0.1 >nul\r\n" +
            "goto espera\r\n" +
            ":copia\r\n" +
            "echo [%date% %time%] copiando os arquivos novos >> \"%LOG%\"\r\n" +
            "robocopy \"%SRC%\" \"%DST%\" /E /R:30 /W:1 /NFL /NDL /NP /NJH >> \"%LOG%\" 2>&1\r\n" +
            "if errorlevel 8 goto falhou\r\n" +
            "echo [%date% %time%] atualizado; abrindo o jogo >> \"%LOG%\"\r\n" +
            "start \"\" \"%DST%\\%EXE%\"\r\n" +
            "exit /b 0\r\n" +
            ":falhou\r\n" +
            "echo [%date% %time%] FALHA ao copiar os arquivos (robocopy) >> \"%LOG%\"\r\n" +
            "start \"\" \"%DST%\\%EXE%\"\r\n" +
            "exit /b 1\r\n";

        /// <summary>
        /// Argumentos do <c>cmd.exe</c> que executam o script do Windows. O par de aspas externo é removido pelo cmd
        /// (<c>/c ""script" arg ..."</c>), o que mantém as aspas internas de cada caminho.
        /// </summary>
        /// <param name="helperPath">Caminho do script .cmd.</param>
        /// <param name="processId">PID do jogo, que o script espera terminar.</param>
        /// <param name="sourceDir">Pasta com os arquivos novos já extraídos.</param>
        /// <param name="installDir">Pasta onde o jogo está instalado.</param>
        /// <param name="exeName">Nome do executável a abrir no fim.</param>
        /// <param name="logPath">Arquivo de registro do que o script fez.</param>
        /// <returns>Texto para <c>ProcessStartInfo.Arguments</c>.</returns>
        public static string WindowsHelperArguments(string helperPath, int processId, string sourceDir, string installDir, string exeName, string logPath) =>
            "/c \"\"" + helperPath + "\" " + processId.ToString(CultureInfo.InvariantCulture) +
            " \"" + TrimSlash(sourceDir) + "\" \"" + TrimSlash(installDir) + "\" \"" + exeName + "\" \"" + logPath + "\"\"";

        private static string TrimSlash(string path) => (path ?? string.Empty).TrimEnd('\\', '/');

        private static string Megabytes(long bytes) =>
            (bytes / (1024.0 * 1024.0)).ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',');

        private static string ToHex(byte[] hash)
        {
            var text = new StringBuilder(hash.Length * 2);

            foreach (byte value in hash)
            {
                text.Append(value.ToString("x2", CultureInfo.InvariantCulture));
            }

            return text.ToString();
        }
    }
}
