using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using NUnit.Framework;
using SovereignOfAshes.Session;

namespace SovereignOfAshes.Tests
{
    /// <summary>Regras da atualização automática: links aceitos, SHA-256, textos e o script de troca de arquivos do Windows.</summary>
    public sealed class UpdateRulesTests
    {
        [TestCase("https://github.com/o/r/releases/download/v1/a.apk", true)]
        [TestCase("HTTPS://EXAMPLE.COM/a", true)]
        [TestCase("http://example.com/a", false)]
        [TestCase("http://127.0.0.1:8765/a", false)]
        [TestCase("ftp://example.com/a", false)]
        [TestCase("file:///C:/a.apk", false)]
        [TestCase("javascript:alert(1)", false)]
        [TestCase("https://", false)]
        [TestCase("a.apk", false)]
        [TestCase("", false)]
        [TestCase(null, false)]
        public void IsHttps_OnlyAcceptsAbsoluteHttpsLinks(string url, bool expected)
        {
            Assert.AreEqual(expected, UpdateRules.IsHttps(url));
        }

        [TestCase("http://127.0.0.1:8765/version.json", true)]
        [TestCase("http://localhost/a", true)]
        [TestCase("http://[::1]:80/a", true)]
        [TestCase("https://127.0.0.1/a", false)]
        [TestCase("http://192.168.0.10/a", false)]
        [TestCase("http://evil.example.com/a", false)]
        [TestCase("http://127.0.0.1.evil.com/a", false)]
        [TestCase("", false)]
        [TestCase(null, false)]
        public void IsLoopbackHttp_OnlyAcceptsTheOwnComputer(string url, bool expected)
        {
            Assert.AreEqual(expected, UpdateRules.IsLoopbackHttp(url));
        }

        [Test]
        public void IsAllowedLink_CombinesHttpsAndOptionalLoopback()
        {
            Assert.IsTrue(UpdateRules.IsAllowedLink("https://a.b/c", false));
            Assert.IsFalse(UpdateRules.IsAllowedLink("http://127.0.0.1/c", false));
            Assert.IsTrue(UpdateRules.IsAllowedLink("http://127.0.0.1/c", true));
            Assert.IsFalse(UpdateRules.IsAllowedLink("http://a.b/c", true));
        }

        [TestCase("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", true)]
        [TestCase("BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD", true)]
        [TestCase("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015a", false)] // 63
        [TestCase("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ada", false)] // 65
        [TestCase("ga7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", false)]
        [TestCase("", false)]
        [TestCase(null, false)]
        public void IsSha256Hex_RequiresExactly64HexCharacters(string text, bool expected)
        {
            Assert.AreEqual(expected, UpdateRules.IsSha256Hex(text));
        }

        [Test]
        public void Sha256_MatchesTheKnownTestVectors()
        {
            Assert.AreEqual("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", UpdateRules.Sha256Hex(Encoding.ASCII.GetBytes("abc")));
            Assert.AreEqual("e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855", UpdateRules.Sha256Hex(new byte[0]));
            Assert.AreEqual("e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855", UpdateRules.Sha256Hex((byte[])null));
        }

        [Test]
        public void Sha256OfFile_ReadsTheWholeFile()
        {
            string file = Path.Combine(Path.GetTempPath(), "sovereign-hash-" + Guid.NewGuid().ToString("N") + ".bin");

            try
            {
                File.WriteAllBytes(file, Encoding.ASCII.GetBytes("abc"));
                Assert.AreEqual("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", UpdateRules.Sha256OfFile(file));
            }
            finally
            {
                File.Delete(file);
            }
        }

        [Test]
        public void SameHash_IgnoresCaseAndSurroundingSpaces_AndRejectsGarbage()
        {
            const string lower = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";

            Assert.IsTrue(UpdateRules.SameHash(lower, lower.ToUpperInvariant()));
            Assert.IsTrue(UpdateRules.SameHash("  " + lower + "\n", lower));
            Assert.IsFalse(UpdateRules.SameHash(lower, "0" + lower.Substring(1)));
            Assert.IsFalse(UpdateRules.SameHash("abc", "abc"), "dois textos iguais mas inválidos não são um hash conferido");
            Assert.IsFalse(UpdateRules.SameHash(null, lower));
            Assert.IsFalse(UpdateRules.SameHash(lower, null));
        }

        [TestCase(0L, "0 KB")]
        [TestCase(1L, "1 KB")]
        [TestCase(524288L, "512 KB")]
        [TestCase(1048575L, "1024 KB")]
        [TestCase(1048576L, "1,0 MB")]
        [TestCase(32200000L, "30,7 MB")]
        [TestCase(-5L, "0 KB")]
        public void FormatSize_UsesPortugueseDecimalComma(long bytes, string expected)
        {
            Assert.AreEqual(expected, UpdateRules.FormatSize(bytes));
        }

        [Test]
        public void FormatProgress_ShowsDoneOfTotal()
        {
            Assert.AreEqual("13,2 de 30,7 MB", UpdateRules.FormatProgress(13800000L, 32200000L));
            Assert.AreEqual("30,7 de 30,7 MB", UpdateRules.FormatProgress(99999999L, 32200000L), "não passa do total");
            Assert.AreEqual("12,0 MB", UpdateRules.FormatProgress(12582912L, 0L), "total desconhecido mostra só o que veio");
            Assert.AreEqual("100 KB de 200 KB", UpdateRules.FormatProgress(102400L, 204800L));
        }

        [Test]
        public void PackageFileName_NeverContainsPathSeparators()
        {
            Assert.AreEqual("SovereignOfAshes-0.4.0.apk", UpdateRules.PackageFileName(UpdatePlatform.Android, "0.4.0"));
            Assert.AreEqual("SovereignOfAshes-0.4.0.zip", UpdateRules.PackageFileName(UpdatePlatform.Windows, "0.4.0"));
            Assert.AreEqual("SovereignOfAshes-novo.apk", UpdateRules.PackageFileName(UpdatePlatform.Android, ""));
            Assert.AreEqual("SovereignOfAshes-novo.zip", UpdateRules.PackageFileName(UpdatePlatform.Windows, null));

            string nasty = UpdateRules.PackageFileName(UpdatePlatform.Android, "1.2/../..\\x:y");
            Assert.IsFalse(nasty.Contains("/") || nasty.Contains("\\") || nasty.Contains(":"), nasty);
        }

        [Test]
        public void IsInside_BlocksZipSlipAndPrefixTricks()
        {
            string root = Path.Combine(Path.GetTempPath(), "sovereign-root");

            Assert.IsTrue(UpdateRules.IsInside(root, Path.Combine(root, "a", "b.txt")));
            Assert.IsTrue(UpdateRules.IsInside(root + Path.DirectorySeparatorChar, Path.Combine(root, "c.txt")));
            Assert.IsFalse(UpdateRules.IsInside(root, Path.Combine(root, "..", "fora.txt")));
            Assert.IsFalse(UpdateRules.IsInside(root, Path.Combine(root, "a", "..", "..", "fora.txt")));
            Assert.IsFalse(UpdateRules.IsInside(root, root + "-irma" + Path.DirectorySeparatorChar + "x.txt"), "pasta irmã com o mesmo prefixo");
            Assert.IsFalse(UpdateRules.IsInside(root, root), "a própria pasta não é um arquivo dentro dela");
            Assert.IsFalse(UpdateRules.IsInside(null, root));
            Assert.IsFalse(UpdateRules.IsInside(root, null));
        }

        [Test]
        public void WindowsHelperScript_IsPureAscii_AndHasTheEssentialSteps()
        {
            foreach (char c in UpdateRules.WindowsHelperScript)
            {
                Assert.Less(c, 128, "o cmd lê o script na página de código do sistema: só ASCII");
            }

            StringAssert.Contains("tasklist", UpdateRules.WindowsHelperScript);
            StringAssert.Contains("robocopy", UpdateRules.WindowsHelperScript);
            StringAssert.Contains("start \"\"", UpdateRules.WindowsHelperScript);
            StringAssert.DoesNotContain("/MIR", UpdateRules.WindowsHelperScript, "nunca apagar arquivos do jogador");
            StringAssert.DoesNotContain("/PURGE", UpdateRules.WindowsHelperScript);
            StringAssert.DoesNotContain("rmdir", UpdateRules.WindowsHelperScript);
            StringAssert.DoesNotContain("del ", UpdateRules.WindowsHelperScript);
        }

        [Test]
        public void WindowsHelperArguments_QuotesEveryPath_AndTrimsTrailingSlashes()
        {
            string args = UpdateRules.WindowsHelperArguments(@"C:\Temp Dir\atualizar.cmd", 4242, @"C:\novo\", @"C:\Jogos\Sovereign of Ashes\", "SovereignOfAshes.exe", @"C:\Temp Dir\log.txt");

            Assert.AreEqual("/c \"\"C:\\Temp Dir\\atualizar.cmd\" 4242 \"C:\\novo\" \"C:\\Jogos\\Sovereign of Ashes\" \"SovereignOfAshes.exe\" \"C:\\Temp Dir\\log.txt\"\"", args);
        }

        // Teste de verdade do script de troca: pastas com espaços e acentos, espera pelo processo e cópia por cima.
        [Test]
        [Platform("Win")]
        public void WindowsHelperScript_WaitsForTheGame_ThenCopiesOverTheInstallFolder_AndReopens()
        {
            string root = Path.Combine(Path.GetTempPath(), "Sovereign Teste Atualização " + Guid.NewGuid().ToString("N").Substring(0, 8));
            string source = Path.Combine(root, "novo");
            string install = Path.Combine(root, "Jogo instalado");
            string helper = Path.Combine(root, "atualizar.cmd");
            string log = Path.Combine(root, "log.txt");

            try
            {
                Directory.CreateDirectory(Path.Combine(source, "dados"));
                Directory.CreateDirectory(Path.Combine(install, "dados"));
                File.WriteAllText(Path.Combine(source, "dados", "a.txt"), "novo");
                File.WriteAllText(Path.Combine(source, "so-no-novo.txt"), "x");
                File.Copy(Path.Combine(Environment.SystemDirectory, "hostname.exe"), Path.Combine(source, "abrir.exe"));
                File.WriteAllText(Path.Combine(install, "dados", "a.txt"), "antigo");
                File.WriteAllText(Path.Combine(install, "so-no-antigo.txt"), "y");
                File.WriteAllText(helper, UpdateRules.WindowsHelperScript, Encoding.ASCII);

                // "O jogo": um processo que demora uns 3 segundos para terminar.
                var game = Process.Start(new ProcessStartInfo("cmd.exe", "/c ping -n 4 127.0.0.1 >nul") { UseShellExecute = false, CreateNoWindow = true });
                var clock = Stopwatch.StartNew();

                var runner = Process.Start(new ProcessStartInfo
                {
                    FileName = Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe",
                    Arguments = UpdateRules.WindowsHelperArguments(helper, game.Id, source, install, "abrir.exe", log),
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WorkingDirectory = Path.GetTempPath()
                });

                Assert.IsTrue(runner.WaitForExit(40000), "o script deveria terminar sozinho");
                clock.Stop();
                Assert.GreaterOrEqual(clock.ElapsedMilliseconds, 1500, "o script precisa esperar o processo do jogo terminar antes de copiar");
                Assert.IsTrue(game.HasExited);

                Assert.AreEqual("novo", File.ReadAllText(Path.Combine(install, "dados", "a.txt")).Trim(), "arquivo trocado por cima");
                Assert.IsTrue(File.Exists(Path.Combine(install, "so-no-novo.txt")), "arquivo novo copiado");
                Assert.IsTrue(File.Exists(Path.Combine(install, "so-no-antigo.txt")), "nada que já existia é apagado");

                Assert.IsTrue(File.Exists(Path.Combine(install, "abrir.exe")), "o executável novo foi copiado");
                string logText = File.ReadAllText(log);
                StringAssert.Contains("atualizado; abrindo o jogo", logText, "o script chegou ao fim e mandou abrir o jogo");
                StringAssert.DoesNotContain("FALHA ao copiar", logText);
                Thread.Sleep(300); // deixa o programa de teste (hostname.exe) fechar antes de apagar a pasta
            }
            finally
            {
                TryDeleteFolder(root);
            }
        }

        [Test]
        [Platform("Win")]
        public void WindowsHelperScript_WhenTheGameIsAlreadyClosed_DoesNotWait()
        {
            string root = Path.Combine(Path.GetTempPath(), "Sovereign Teste Rapido " + Guid.NewGuid().ToString("N").Substring(0, 8));
            string source = Path.Combine(root, "novo");
            string install = Path.Combine(root, "instalado");

            try
            {
                Directory.CreateDirectory(source);
                Directory.CreateDirectory(install);
                File.WriteAllText(Path.Combine(source, "a.txt"), "1");
                File.Copy(Path.Combine(Environment.SystemDirectory, "hostname.exe"), Path.Combine(source, "abrir.exe"));
                File.WriteAllText(Path.Combine(root, "atualizar.cmd"), UpdateRules.WindowsHelperScript, Encoding.ASCII);

                var clock = Stopwatch.StartNew();
                var runner = Process.Start(new ProcessStartInfo
                {
                    FileName = Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe",
                    Arguments = UpdateRules.WindowsHelperArguments(Path.Combine(root, "atualizar.cmd"), 999999, source, install, "abrir.exe", Path.Combine(root, "log.txt")),
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WorkingDirectory = Path.GetTempPath()
                });

                Assert.IsTrue(runner.WaitForExit(30000));
                Assert.Less(clock.ElapsedMilliseconds, 15000, "um PID que não existe não pode travar o script");
                Assert.IsTrue(File.Exists(Path.Combine(install, "a.txt")));
            }
            finally
            {
                TryDeleteFolder(root);
            }
        }

        // O programa de teste aberto no fim do script pode levar um instante para fechar e soltar os arquivos.
        private static void TryDeleteFolder(string path)
        {
            for (int attempt = 0; attempt < 15; attempt++)
            {
                try
                {
                    if (Directory.Exists(path))
                    {
                        Directory.Delete(path, true);
                    }

                    return;
                }
                catch (IOException)
                {
                    Thread.Sleep(200);
                }
                catch (UnauthorizedAccessException)
                {
                    Thread.Sleep(200);
                }
            }
        }
    }
}
