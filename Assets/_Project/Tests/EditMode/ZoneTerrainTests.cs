using NUnit.Framework;
using SovereignOfAshes.Presentation;
using SovereignOfAshes.Presentation.Art;
using UnityEngine;

namespace SovereignOfAshes.Tests
{
    /// <summary>Terreno de cada anel (Santuário, Civilização e Ermos).</summary>
    public sealed class ZoneTerrainTests
    {
        // Não usamos ArtLibrary.Dispose aqui: ele chama Destroy, que no modo de edição vira erro. As texturas são destruídas à mão.
        private static Texture2D Make(ArtLibrary art, int ring)
        {
            var colors = GuiTheme.RingColors(ring);
            return art.CreateZoneTerrain(ring, 64, colors.Dark, colors.Mid, colors.Light, 11 + ring * 13);
        }

        [Test]
        public void EachRing_GetsItsOwnTileableTexture()
        {
            var art = new ArtLibrary();
            Texture2D[] rings = { Make(art, 0), Make(art, 1), Make(art, 2) };

            try
            {
                foreach (Texture2D texture in rings)
                {
                    Assert.AreEqual(64, texture.width);
                    Assert.AreEqual(64, texture.height);
                    Assert.AreEqual(TextureWrapMode.Repeat, texture.wrapMode);
                    Assert.AreEqual(FilterMode.Point, texture.filterMode);

                    foreach (Color pixel in texture.GetPixels())
                    {
                        Assert.AreEqual(1f, pixel.a, 0.001f, "O terreno não pode ter buracos transparentes.");
                    }
                }

                for (int a = 0; a < rings.Length; a++)
                {
                    for (int b = a + 1; b < rings.Length; b++)
                    {
                        Color[] first = rings[a].GetPixels();
                        Color[] second = rings[b].GetPixels();
                        int different = 0;

                        for (int i = 0; i < first.Length; i++)
                        {
                            if (Mathf.Abs(first[i].r - second[i].r) + Mathf.Abs(first[i].g - second[i].g) + Mathf.Abs(first[i].b - second[i].b) > 0.1f)
                            {
                                different++;
                            }
                        }

                        Assert.Greater(different, first.Length / 2, $"Os anéis {a} e {b} deveriam ter terrenos bem diferentes.");
                    }
                }
            }
            finally
            {
                foreach (Texture2D texture in rings)
                {
                    Object.DestroyImmediate(texture);
                }
            }
        }

        [Test]
        public void Terrain_IsDeterministicForTheSameSeed_AndHasDetail()
        {
            var art = new ArtLibrary();

            for (int ring = 0; ring < 3; ring++)
            {
                Texture2D firstTexture = Make(art, ring);
                Texture2D secondTexture = Make(art, ring);

                try
                {
                    Color[] first = firstTexture.GetPixels();
                    CollectionAssert.AreEqual(first, secondTexture.GetPixels());

                    // Tem detalhe: não é uma cor chapada.
                    float min = 1f;
                    float max = 0f;

                    foreach (Color pixel in first)
                    {
                        float luma = pixel.grayscale;
                        min = Mathf.Min(min, luma);
                        max = Mathf.Max(max, luma);
                    }

                    Assert.Greater(max - min, 0.25f, $"O terreno do anel {ring} está sem contraste.");
                }
                finally
                {
                    Object.DestroyImmediate(firstTexture);
                    Object.DestroyImmediate(secondTexture);
                }
            }
        }
    }
}
