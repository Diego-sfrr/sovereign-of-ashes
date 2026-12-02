using System;
using NUnit.Framework;
using SovereignOfAshes.Session;

namespace SovereignOfAshes.Tests
{
    /// <summary>Tamanho, translucidez e visibilidade de cada elemento da tela de jogo (preferências do jogador).</summary>
    public sealed class HudPartSettingsTests
    {
        [Test]
        public void Defaults_AreNormalSizeAndFullOpacity()
        {
            var settings = new GameSettings();

            foreach (HudPart part in (HudPart[])Enum.GetValues(typeof(HudPart)))
            {
                Assert.AreEqual(100, settings.GetPartScale(part), part.ToString());
                Assert.IsFalse(settings.IsPartDimmed(part), part.ToString());
            }

            Assert.IsFalse(settings.HasCustomPartLayout);
        }

        [Test]
        public void EveryPart_HasASlot()
        {
            Assert.AreEqual(GameSettings.HudPartCount, Enum.GetValues(typeof(HudPart)).Length);
        }

        [Test]
        public void SetPartScale_SnapsToTheStep_AndStaysInsideTheLimits()
        {
            var settings = new GameSettings();

            settings.SetPartScale(HudPart.Legend, 84);
            Assert.AreEqual(80, settings.GetPartScale(HudPart.Legend));

            settings.SetPartScale(HudPart.Legend, 200);
            Assert.AreEqual(GameSettings.MaxPartScale, settings.GetPartScale(HudPart.Legend));

            settings.SetPartScale(HudPart.Legend, 0);
            Assert.AreEqual(GameSettings.MinPartScale, settings.GetPartScale(HudPart.Legend));

            settings.SetPartScale(HudPart.Legend, -50);
            Assert.AreEqual(GameSettings.MinPartScale, settings.GetPartScale(HudPart.Legend));
            Assert.AreEqual(0.6f, settings.GetPartScaleFactor(HudPart.Legend), 0.0001f);
        }

        [Test]
        public void ChangingOnePart_DoesNotTouchTheOthers()
        {
            var settings = new GameSettings();
            settings.SetPartScale(HudPart.Hand, 70);
            settings.SetPartDimmed(HudPart.Toasts, true);

            Assert.AreEqual(70, settings.GetPartScale(HudPart.Hand));
            Assert.IsTrue(settings.IsPartDimmed(HudPart.Toasts));
            Assert.AreEqual(100, settings.GetPartScale(HudPart.EndTurn));
            Assert.IsFalse(settings.IsPartDimmed(HudPart.Hand));
            Assert.IsTrue(settings.HasCustomPartLayout);

            settings.SetPartDimmed(HudPart.Toasts, false);
            Assert.IsFalse(settings.IsPartDimmed(HudPart.Toasts));
        }

        [Test]
        public void ResetPartLayout_RestoresNormalSizes_ButKeepsWhatIsHidden()
        {
            var settings = new GameSettings { HiddenElements = GameSettings.HideLegend | GameSettings.HidePiles };
            settings.SetPartScale(HudPart.Civilizations, 130);
            settings.SetPartDimmed(HudPart.TurnBanner, true);

            settings.ResetPartLayout();

            Assert.IsFalse(settings.HasCustomPartLayout);
            Assert.AreEqual(GameSettings.HideLegend | GameSettings.HidePiles, settings.HiddenElements);
        }

        [Test]
        public void RoundTrip_KeepsSizesDimmingAndHiddenElements()
        {
            var settings = new GameSettings { HiddenElements = GameSettings.SimpleHud | GameSettings.HideTurnBanner | GameSettings.HideToasts };
            settings.SetPartScale(HudPart.EndTurn, 60);
            settings.SetPartScale(HudPart.Hand, 140);
            settings.SetPartScale(HudPart.Tips, 90);
            settings.SetPartDimmed(HudPart.Legend, true);
            settings.SetPartDimmed(HudPart.EndTurn, true);

            GameSettings loaded = GameSettings.Parse(settings.Serialize());

            foreach (HudPart part in (HudPart[])Enum.GetValues(typeof(HudPart)))
            {
                Assert.AreEqual(settings.GetPartScale(part), loaded.GetPartScale(part), part.ToString());
                Assert.AreEqual(settings.IsPartDimmed(part), loaded.IsPartDimmed(part), part.ToString());
            }

            Assert.AreEqual(settings.HiddenElements, loaded.HiddenElements);
            Assert.AreEqual(settings.DimmedParts, loaded.DimmedParts);
        }

        [Test]
        public void Parse_IgnoresCorruptedPartValues()
        {
            GameSettings loaded = GameSettings.Parse("ps99=50;psx=80;ps=70;ps3=9999;ps4=-5;ps5=abc;dim=-1;ps2=80");

            Assert.AreEqual(GameSettings.MaxPartScale, loaded.GetPartScale((HudPart)3));
            Assert.AreEqual(GameSettings.MinPartScale, loaded.GetPartScale((HudPart)4));
            Assert.AreEqual(100, loaded.GetPartScale((HudPart)5));
            Assert.AreEqual(80, loaded.GetPartScale((HudPart)2));
            Assert.AreEqual(0, loaded.DimmedParts);
            Assert.AreEqual(100, loaded.GetPartScale((HudPart)99), "um elemento que não existe devolve o tamanho normal");
        }

        [Test]
        public void Parse_OldSaves_StillLoad_AndNewHideBitsAreAccepted()
        {
            // Salvamentos antigos não têm tamanhos nem os bits novos: tudo cai no padrão.
            GameSettings old = GameSettings.Parse("difficulty=1;hid=14;uis=2");
            Assert.AreEqual(14, old.HiddenElements);
            Assert.IsFalse(old.HasCustomPartLayout);

            GameSettings modern = GameSettings.Parse("hid=" + (GameSettings.HideLegend | GameSettings.HideToasts));
            Assert.AreEqual(GameSettings.HideLegend | GameSettings.HideToasts, modern.HiddenElements);

            GameSettings overflow = GameSettings.Parse("hid=999999");
            Assert.AreEqual(999999 & GameSettings.AllHideMask, overflow.HiddenElements);
        }

        [Test]
        public void Clone_IsIndependent()
        {
            var settings = new GameSettings();
            settings.SetPartScale(HudPart.Chronicle, 120);
            settings.SetPartDimmed(HudPart.Intervention, true);

            GameSettings copy = settings.Clone();
            copy.SetPartScale(HudPart.Chronicle, 60);
            copy.SetPartDimmed(HudPart.Intervention, false);

            Assert.AreEqual(120, settings.GetPartScale(HudPart.Chronicle));
            Assert.IsTrue(settings.IsPartDimmed(HudPart.Intervention));
            Assert.AreEqual(60, copy.GetPartScale(HudPart.Chronicle));
            Assert.IsFalse(copy.IsPartDimmed(HudPart.Intervention));
        }

        [Test]
        public void SimpleHud_IsStillTheDefault_AndIgnoresTheNewBits()
        {
            var settings = new GameSettings();
            Assert.AreEqual(GameSettings.SimpleHud, settings.HiddenElements);
            Assert.AreEqual(0, GameSettings.SimpleHud & ~GameSettings.ClassicHideMask);
        }
    }
}
