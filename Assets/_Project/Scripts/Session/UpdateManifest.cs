using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace SovereignOfAshes.Session
{
    /// <summary>Sistemas que sabem se atualizar sozinhos (o resto só abre a página de download).</summary>
    public enum UpdatePlatform
    {
        /// <summary>Celular Android: o jogo baixa o APK e abre o instalador do Android por cima do app atual.</summary>
        Android,

        /// <summary>Windows: o jogo baixa o zip, confere, troca os arquivos e abre de novo.</summary>
        Windows
    }

    /// <summary>Arquivo que o jogo baixa direto: link, impressão digital (SHA-256) e tamanho aproximado.</summary>
    public sealed class UpdateAsset
    {
        /// <summary>Cria a descrição de um arquivo de atualização.</summary>
        /// <param name="url">Link direto do arquivo.</param>
        /// <param name="sha256">SHA-256 do arquivo em hexadecimal (64 caracteres).</param>
        /// <param name="size">Tamanho em bytes (0 se não informado).</param>
        public UpdateAsset(string url, string sha256, long size)
        {
            Url = url;
            Sha256 = sha256.ToLowerInvariant();
            Size = size;
        }

        /// <summary>Link direto do arquivo.</summary>
        public string Url { get; }

        /// <summary>SHA-256 do arquivo em hexadecimal minúsculo.</summary>
        public string Sha256 { get; }

        /// <summary>Tamanho em bytes (0 se não informado).</summary>
        public long Size { get; }
    }

    /// <summary>
    /// Descrição da versão mais nova do jogo, lida de um arquivo <c>version.json</c> público:
    /// <c>{"version": "0.4.0", "url": "https://...", "notes": "O que mudou", "apkUrl": "...", "apkSha256": "...",
    /// "zipUrl": "...", "zipSha256": "..."}</c>. Só <c>version</c> e <c>url</c> são obrigatórios; com os campos do APK ou do
    /// zip (link direto + SHA-256) o jogo consegue baixar e instalar a atualização sozinho, por cima do jogo instalado.
    /// </summary>
    public sealed class UpdateManifest
    {
        /// <summary>Número da versão mais nova (ex.: <c>0.4.0</c>).</summary>
        public string Version { get; private set; }

        /// <summary>Link da página de download (plano B quando não dá para atualizar sozinho).</summary>
        public string Url { get; private set; }

        /// <summary>Resumo curto do que mudou (pode ser vazio).</summary>
        public string Notes { get; private set; }

        /// <summary>APK para Android (nulo se o manifesto não trouxe link direto e SHA-256 válidos).</summary>
        public UpdateAsset Apk { get; private set; }

        /// <summary>Zip para Windows (nulo se o manifesto não trouxe link direto e SHA-256 válidos).</summary>
        public UpdateAsset Zip { get; private set; }

        /// <summary>Arquivo de atualização do sistema informado, ou nulo se este sistema não tem download direto.</summary>
        /// <param name="platform">Sistema do jogador.</param>
        /// <returns>O arquivo ou <c>null</c>.</returns>
        public UpdateAsset AssetFor(UpdatePlatform platform) => platform == UpdatePlatform.Android ? Apk : Zip;

        /// <summary>
        /// Lê o texto do manifesto. Nunca lança exceção: texto inválido, sem versão ou com link que não seja https
        /// devolve <c>false</c>.
        /// </summary>
        /// <param name="json">Conteúdo do arquivo (pode ser nulo).</param>
        /// <param name="manifest">Manifesto lido.</param>
        /// <returns>Verdadeiro se o texto era um manifesto válido.</returns>
        public static bool TryParse(string json, out UpdateManifest manifest) => TryParse(json, false, out manifest);

        /// <summary>
        /// Lê o texto do manifesto. Nunca lança exceção. Os links precisam ser https; o único http aceito é o do próprio
        /// computador (<c>127.0.0.1</c>/<c>localhost</c>) e só quando <paramref name="allowLoopbackHttp"/> é verdadeiro
        /// (testes de atualização feitos com um servidor local).
        /// </summary>
        /// <param name="json">Conteúdo do arquivo (pode ser nulo).</param>
        /// <param name="allowLoopbackHttp">Aceita links http que apontem para o próprio computador.</param>
        /// <param name="manifest">Manifesto lido.</param>
        /// <returns>Verdadeiro se o texto era um manifesto válido.</returns>
        public static bool TryParse(string json, bool allowLoopbackHttp, out UpdateManifest manifest)
        {
            manifest = null;

            if (string.IsNullOrWhiteSpace(json))
            {
                return false;
            }

            string version = Field(json, "version");
            string url = Field(json, "url");

            if (string.IsNullOrEmpty(version) || !GameVersion.IsValid(version) || !UpdateRules.IsAllowedLink(url, allowLoopbackHttp))
            {
                return false;
            }

            manifest = new UpdateManifest
            {
                Version = version,
                Url = url,
                Notes = Field(json, "notes") ?? string.Empty,
                Apk = Asset(json, "apk", allowLoopbackHttp),
                Zip = Asset(json, "zip", allowLoopbackHttp)
            };
            return true;
        }

        // Sem link direto seguro e SHA-256 válido não há download automático: o jogador só vê o botão de baixar pelo site.
        private static UpdateAsset Asset(string json, string prefix, bool allowLoopbackHttp)
        {
            string url = Field(json, prefix + "Url");
            string hash = Field(json, prefix + "Sha256");

            if (!UpdateRules.IsAllowedLink(url, allowLoopbackHttp) || !UpdateRules.IsSha256Hex(hash))
            {
                return null;
            }

            return new UpdateAsset(url, hash, NumberField(json, prefix + "Size"));
        }

        private static string Field(string json, string key)
        {
            Match match = Regex.Match(json, "\"" + key + "\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
            return match.Success ? Unescape(match.Groups[1].Value) : null;
        }

        // Desfaz os escapes do JSON (\" \\ \/ \n \uXXXX). O Windows PowerShell 5.1 escreve & e ' como & e '.
        private static string Unescape(string raw) =>
            Regex.Replace(raw, @"\\(u[0-9a-fA-F]{4}|.)", match =>
            {
                string code = match.Groups[1].Value;

                if (code.Length == 5)
                {
                    return ((char)Convert.ToInt32(code.Substring(1), 16)).ToString();
                }

                switch (code[0])
                {
                    case 'n':
                    case 'r':
                    case 't':
                        return " ";
                    case 'b':
                    case 'f':
                        return string.Empty;
                    default:
                        return code; // \" \\ \/ viram o próprio caractere
                }
            });

        private static long NumberField(string json, string key)
        {
            Match match = Regex.Match(json, "\"" + key + "\"\\s*:\\s*\"?(\\d{1,12})\"?");
            return match.Success && long.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out long value) ? value : 0L;
        }
    }

    /// <summary>Comparação de números de versão no formato <c>1.2.3</c>.</summary>
    public static class GameVersion
    {
        /// <summary>Se o texto é uma versão com 1 a 4 números separados por ponto.</summary>
        /// <param name="version">Texto a testar.</param>
        /// <returns>Verdadeiro se for válido.</returns>
        public static bool IsValid(string version) =>
            !string.IsNullOrWhiteSpace(version) && Regex.IsMatch(version.Trim(), @"^\d{1,6}(\.\d{1,6}){0,3}$");

        /// <summary>Se <paramref name="latest"/> é estritamente mais nova que <paramref name="current"/>.</summary>
        /// <param name="current">Versão instalada.</param>
        /// <param name="latest">Versão publicada.</param>
        /// <returns>Falso se alguma das duas for inválida ou se não for mais nova.</returns>
        public static bool IsNewer(string current, string latest)
        {
            if (!IsValid(current) || !IsValid(latest))
            {
                return false;
            }

            string[] a = current.Trim().Split('.');
            string[] b = latest.Trim().Split('.');
            int length = Math.Max(a.Length, b.Length);

            for (int i = 0; i < length; i++)
            {
                int x = i < a.Length ? int.Parse(a[i]) : 0;
                int y = i < b.Length ? int.Parse(b[i]) : 0;

                if (y != x)
                {
                    return y > x;
                }
            }

            return false;
        }
    }
}
