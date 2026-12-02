using NUnit.Framework;
using SovereignOfAshes.Presentation;
using SovereignOfAshes.Presentation.Art;
using UnityEngine;

namespace SovereignOfAshes.Tests
{
    /// <summary>Arte que muda com o tema de cores (logo e emblema).</summary>
    public sealed class ThemeArtTests
    {
        [Test]
        public void LogoFor_PicksThePaintingThatMatchesThePalette()
        {
            Assert.AreEqual(ArtCatalog.LogoEmeraldPath, ArtCatalog.LogoFor(PaletteKind.Emerald));
            Assert.AreEqual(ArtCatalog.LogoPath, ArtCatalog.LogoFor(PaletteKind.Ember));
            Assert.AreNotEqual(ArtCatalog.LogoPath, ArtCatalog.LogoEmeraldPath);
        }

        [Test]
        public void BothLogos_ExistInResources_WithTheSameShape()
        {
            var gold = Resources.Load<Texture2D>(ArtCatalog.LogoPath);
            var green = Resources.Load<Texture2D>(ArtCatalog.LogoEmeraldPath);

            Assert.IsNotNull(gold, "Falta Resources/UI/logo.");
            Assert.IsNotNull(green, "Falta Resources/UI/logo_emerald (logo verde do tema Esmeralda).");
            Assert.AreEqual(gold.width, green.width);
            Assert.AreEqual(gold.height, green.height);
            Assert.AreEqual(ArtCatalog.TrueAspect(gold), ArtCatalog.TrueAspect(green), 0.0001f);
        }

        [Test]
        public void EmeraldEmblemPalette_ColorsTheWholeCoreSpriteInGreen()
        {
            Assert.IsTrue(PixelSprites.TryGet("core", out PixelSpriteDefinition core));
            PixelColor[] pixels = PixelGrid.Rasterize(core, PixelPalette.EmeraldEmblem);
            int green = 0;

            foreach (PixelColor pixel in pixels)
            {
                if (pixel.A > 0 && pixel.G >= pixel.R && pixel.G >= pixel.B)
                {
                    green++;
                }
            }

            Assert.Greater(green, 60, "O emblema esmeralda deveria ser predominantemente verde.");
        }
    }
}
