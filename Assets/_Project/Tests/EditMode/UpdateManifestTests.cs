using NUnit.Framework;
using SovereignOfAshes.Session;

namespace SovereignOfAshes.Tests
{
    public sealed class UpdateManifestTests
    {
        [TestCase("0.3.0", "0.4.0", true)]
        [TestCase("0.3.0", "0.3.1", true)]
        [TestCase("0.9.0", "0.10.0", true)]
        [TestCase("0.3.0", "0.3.0", false)]
        [TestCase("0.4.0", "0.3.9", false)]
        [TestCase("1.0", "1.0.0", false)]
        [TestCase("1.0", "1.0.1", true)]
        [TestCase("abc", "1.0", false)]
        [TestCase("1.0", "", false)]
        [TestCase(null, "1.0", false)]
        public void IsNewer_ComparesNumerically(string current, string latest, bool expected)
        {
            Assert.AreEqual(expected, GameVersion.IsNewer(current, latest));
        }

        [Test]
        public void TryParse_ReadsAValidManifest()
        {
            const string json = "{\n  \"version\": \"0.4.0\",\n  \"url\": \"https://www.mediafire.com/file/x/y.zip/file\",\n  \"notes\": \"Novo chefe\"\n}";

            Assert.IsTrue(UpdateManifest.TryParse(json, out UpdateManifest manifest));
            Assert.AreEqual("0.4.0", manifest.Version);
            Assert.AreEqual("https://www.mediafire.com/file/x/y.zip/file", manifest.Url);
            Assert.AreEqual("Novo chefe", manifest.Notes);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("not json")]
        [TestCase("{\"version\": \"0.4.0\"}")]
        [TestCase("{\"url\": \"https://a.b/c\"}")]
        [TestCase("{\"version\": \"x.y\", \"url\": \"https://a.b/c\"}")]
        [TestCase("{\"version\": \"0.4.0\", \"url\": \"http://insecure.example/c\"}")]
        [TestCase("{\"version\": \"0.4.0\", \"url\": \"javascript:alert(1)\"}")]
        public void TryParse_RejectsInvalidOrUnsafeManifests(string json)
        {
            Assert.IsFalse(UpdateManifest.TryParse(json, out UpdateManifest manifest));
            Assert.IsNull(manifest);
        }

        private const string HashA = "0123456789ABCDEF0123456789abcdef0123456789abcdef0123456789abcdef";
        private const string HashB = "fedcba9876543210fedcba9876543210fedcba9876543210fedcba9876543210";

        [Test]
        public void TryParse_ReadsDirectDownloads_ForAndroidAndWindows()
        {
            string json = "{\"version\":\"0.4.0\",\"url\":\"https://x.y/pagina\",\"notes\":\"n\"," +
                          "\"apkUrl\":\"https://github.com/o/r/releases/download/v0.4.0/a.apk\",\"apkSha256\":\"" + HashA + "\",\"apkSize\":32200000," +
                          "\"zipUrl\":\"https://github.com/o/r/releases/download/v0.4.0/a.zip\",\"zipSha256\":\"" + HashB + "\",\"zipSize\":\"120000000\"}";

            Assert.IsTrue(UpdateManifest.TryParse(json, out UpdateManifest manifest));
            Assert.AreEqual("https://github.com/o/r/releases/download/v0.4.0/a.apk", manifest.Apk.Url);
            Assert.AreEqual(HashA.ToLowerInvariant(), manifest.Apk.Sha256, "o hash é guardado em minúsculas");
            Assert.AreEqual(32200000L, manifest.Apk.Size);
            Assert.AreEqual(120000000L, manifest.Zip.Size);
            Assert.AreSame(manifest.Apk, manifest.AssetFor(UpdatePlatform.Android));
            Assert.AreSame(manifest.Zip, manifest.AssetFor(UpdatePlatform.Windows));
            Assert.AreEqual("https://x.y/pagina", manifest.Url, "o campo apkUrl não pode vazar para url");
        }

        [Test]
        public void TryParse_DecodesJsonEscapes_LikeUnicodeAmpersandAndQuotes()
        {
            // O Windows PowerShell 5.1 escreve "&" como & e "'" como ' no ConvertTo-Json.
            string json = "{\"version\":\"0.4.0\",\"url\":\"https://x.y/p?a=1\\u0026b=2\",\"notes\":\"Ela \\u0027atualiza\\u0027 \\\"sozinha\\\"\\ne rapido\"," +
                          "\"apkUrl\":\"https:\\/\\/x.y\\/a.apk?v=1\\u0026t=2\",\"apkSha256\":\"" + HashB + "\"}";

            Assert.IsTrue(UpdateManifest.TryParse(json, out UpdateManifest manifest));
            Assert.AreEqual("https://x.y/p?a=1&b=2", manifest.Url);
            Assert.AreEqual("Ela 'atualiza' \"sozinha\" e rapido", manifest.Notes);
            Assert.AreEqual("https://x.y/a.apk?v=1&t=2", manifest.Apk.Url);
        }

        [Test]
        public void TryParse_WithoutDirectDownloads_StillWorks_AndHasNoAssets()
        {
            Assert.IsTrue(UpdateManifest.TryParse("{\"version\":\"0.4.0\",\"url\":\"https://x.y/p\"}", out UpdateManifest manifest));
            Assert.IsNull(manifest.Apk);
            Assert.IsNull(manifest.Zip);
            Assert.IsNull(manifest.AssetFor(UpdatePlatform.Android));
            Assert.AreEqual(string.Empty, manifest.Notes);
        }

        [TestCase("\"apkUrl\":\"https://x.y/a.apk\"")] // sem hash
        [TestCase("\"apkUrl\":\"https://x.y/a.apk\",\"apkSha256\":\"abc\"")] // hash curto
        [TestCase("\"apkUrl\":\"https://x.y/a.apk\",\"apkSha256\":\"" + "zz23456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef" + "\"")] // não é hexadecimal
        [TestCase("\"apkUrl\":\"http://x.y/a.apk\",\"apkSha256\":\"" + HashB + "\"")] // http não vale
        [TestCase("\"apkUrl\":\"ftp://x.y/a.apk\",\"apkSha256\":\"" + HashB + "\"")]
        [TestCase("\"apkUrl\":\"javascript:alert(1)\",\"apkSha256\":\"" + HashB + "\"")]
        [TestCase("\"apkSha256\":\"" + HashB + "\"")] // sem link
        public void TryParse_DiscardsUnsafeOrIncompleteDirectDownloads(string fields)
        {
            Assert.IsTrue(UpdateManifest.TryParse("{\"version\":\"0.4.0\",\"url\":\"https://x.y/p\"," + fields + "}", out UpdateManifest manifest));
            Assert.IsNull(manifest.Apk, "sem link https e SHA-256 válidos não há download automático");
        }

        [Test]
        public void TryParse_AcceptsLoopbackHttp_OnlyForLocalTests()
        {
            string json = "{\"version\":\"0.9.0\",\"url\":\"http://127.0.0.1:8765/\",\"apkUrl\":\"http://127.0.0.1:8765/a.apk\",\"apkSha256\":\"" + HashB + "\"}";

            Assert.IsFalse(UpdateManifest.TryParse(json, out _), "http nunca vale no uso normal");
            Assert.IsTrue(UpdateManifest.TryParse(json, true, out UpdateManifest local));
            Assert.AreEqual("http://127.0.0.1:8765/a.apk", local.Apk.Url);

            string remote = "{\"version\":\"0.9.0\",\"url\":\"http://example.com/\"}";
            Assert.IsFalse(UpdateManifest.TryParse(remote, true, out _), "mesmo no teste local, http de fora é recusado");
        }

        [Test]
        public void PanelOffsets_SurviveSaveLoadAndClone()
        {
            var settings = new GameSettings();
            settings.SetPanelOffset(0, 120, -40);
            settings.SetPanelOffset(2, -300, 75);

            GameSettings loaded = GameSettings.Parse(settings.Serialize());
            Assert.AreEqual((120, -40), loaded.GetPanelOffset(0));
            Assert.AreEqual((0, 0), loaded.GetPanelOffset(1));
            Assert.AreEqual((-300, 75), loaded.GetPanelOffset(2));
            Assert.AreEqual((120, -40), settings.Clone().GetPanelOffset(0));
        }

        [Test]
        public void PanelOffsets_AreClampedAndIgnoreInvalidIndexes()
        {
            var settings = new GameSettings();
            settings.SetPanelOffset(1, 999999, -999999);
            settings.SetPanelOffset(7, 5, 5);

            Assert.AreEqual((4000, -4000), settings.GetPanelOffset(1));
            Assert.AreEqual((0, 0), settings.GetPanelOffset(7));
            Assert.AreEqual((0, 0), GameSettings.Parse("po9=5;pox=3;po1=abc").GetPanelOffset(0));
        }

        [Test]
        public void SimpleHudIsTheDefault_AndGuidedStateSurvivesSaveAndLoad()
        {
            var fresh = new GameSettings();
            Assert.AreEqual(GameSettings.SimpleHud, fresh.HiddenElements);
            Assert.IsTrue(fresh.GuidedTips);
            Assert.AreEqual(0, fresh.TipsSeen);
            Assert.AreEqual(0, fresh.GamesStarted);

            var settings = new GameSettings { GuidedTips = false, TipsSeen = 5, GamesStarted = 3, HiddenElements = 0, UiScaleIndex = 1 };
            GameSettings loaded = GameSettings.Parse(settings.Serialize());
            Assert.IsFalse(loaded.GuidedTips);
            Assert.AreEqual(5, loaded.TipsSeen);
            Assert.AreEqual(3, loaded.GamesStarted);
            Assert.AreEqual(0, loaded.HiddenElements);
            Assert.AreEqual(1, loaded.UiScaleIndex);
            Assert.AreEqual(0.9f, loaded.UiScale, 0.0001f);
            Assert.AreEqual(3, settings.Clone().GamesStarted);
        }

        [Test]
        public void ColorTheme_DefaultsToEmeraldAndIsSaved()
        {
            Assert.AreEqual(0, new GameSettings().ColorTheme);

            var ember = new GameSettings { ColorTheme = 1 };
            Assert.AreEqual(1, GameSettings.Parse(ember.Serialize()).ColorTheme);
            Assert.AreEqual(1, ember.Clone().ColorTheme);
            Assert.AreEqual(1, GameSettings.Parse("col=99").ColorTheme);
            Assert.AreEqual(0, GameSettings.Parse("col=-3").ColorTheme);
        }

        [Test]
        public void Foliage_IsOnByDefaultAndIsSaved()
        {
            Assert.IsTrue(new GameSettings().Foliage);

            var off = new GameSettings { Foliage = false };
            Assert.IsFalse(GameSettings.Parse(off.Serialize()).Foliage);
            Assert.IsFalse(off.Clone().Foliage);
            Assert.IsTrue(GameSettings.Parse("hid=0").Foliage);
        }

        [Test]
        public void UiScaleAndHiddenMask_AreClamped()
        {
            Assert.AreEqual(3, GameSettings.Parse("uis=99").UiScaleIndex);
            Assert.AreEqual(0, GameSettings.Parse("uis=-4").UiScaleIndex);
            Assert.AreEqual(GameSettings.AllHideMask & 99999, GameSettings.Parse("hid=99999").HiddenElements);
            Assert.AreEqual(0, GameSettings.Parse("games=-5").GamesStarted);
        }

        [Test]
        public void TutorialDone_SurvivesSaveAndLoad()
        {
            var settings = new GameSettings { TutorialDone = true };

            Assert.IsTrue(GameSettings.Parse(settings.Serialize()).TutorialDone);
            Assert.IsTrue(settings.Clone().TutorialDone);
            Assert.IsFalse(GameSettings.Parse(string.Empty).TutorialDone);
        }
    }
}
