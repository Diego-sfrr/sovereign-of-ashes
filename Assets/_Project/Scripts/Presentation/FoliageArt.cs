using System;
using UnityEngine;

namespace SovereignOfAshes.Presentation
{
    /// <summary>
    /// Folhagem em pixel art gerada por código (sem arquivos de imagem): vinhas penduradas que balançam, galhos de
    /// canto para os painéis, folhas soltas e moitas floridas. As cores vêm da paleta do jogo.
    /// </summary>
    public sealed class FoliageSet : IDisposable
    {
        private readonly Texture2D[] _vines;
        private readonly Texture2D _sprig;
        private readonly Texture2D _leaf;
        private readonly Texture2D[] _bushes;
        private bool _disposed;

        /// <summary>
        /// Gera as texturas.
        /// </summary>
        /// <param name="stem">Cor do caule.</param>
        /// <param name="dark">Verde escuro das folhas.</param>
        /// <param name="light">Verde claro das folhas.</param>
        /// <param name="bloom">Cor das florzinhas.</param>
        public FoliageSet(Color stem, Color dark, Color light, Color bloom)
        {
            _vines = new[]
            {
                MakeVine(36, 120, 3, stem, dark, light, bloom),
                MakeVine(32, 144, 8, stem, dark, light, bloom),
                MakeVine(40, 96, 15, stem, dark, light, bloom)
            };
            _sprig = MakeSprig(32, 21, stem, dark, light, bloom);
            _leaf = MakeLeaf(14, 8, dark, light);
            _bushes = new[]
            {
                MakeBush(96, 56, 5, dark, light, bloom),
                MakeBush(80, 48, 9, dark, light, bloom)
            };
        }

        /// <summary>
        /// Desenha uma vinha pendurada; ela balança de leve (as fatias de baixo se mexem mais que as de cima).
        /// </summary>
        /// <param name="variant">Qual das vinhas (0 a 2).</param>
        /// <param name="x">X do canto superior esquerdo.</param>
        /// <param name="y">Y do topo.</param>
        /// <param name="scale">Ampliação (cada pixel da arte vira <paramref name="scale"/> pontos).</param>
        /// <param name="phase">Fase do balanço.</param>
        /// <param name="alpha">Opacidade.</param>
        public void DrawVine(int variant, float x, float y, float scale, float phase, float alpha)
        {
            Texture2D texture = _vines[Mathf.Abs(variant) % _vines.Length];
            float drawWidth = texture.width * scale;
            float bandHeight = texture.height * scale / 4f;
            Color previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha * GuiTheme.PartAlpha);

            for (int band = 0; band < 4; band++)
            {
                float sway = Mathf.Sin(Time.unscaledTime * 0.9f + phase) * band * 0.65f * scale;
                var rect = new Rect(x + sway, y + band * bandHeight, drawWidth, bandHeight + 0.6f);
                GUI.DrawTextureWithTexCoords(rect, texture, new Rect(0f, 1f - (band + 1f) / 4f, 1f, 0.25f));
            }

            GUI.color = previous;
        }

        /// <summary>Galho de canto (nasce no canto superior esquerdo; os espelhos servem aos outros cantos).</summary>
        /// <param name="rect">Área.</param>
        /// <param name="flipX">Espelhar na horizontal.</param>
        /// <param name="flipY">Espelhar na vertical.</param>
        public void DrawSprig(Rect rect, bool flipX, bool flipY)
        {
            GUI.DrawTextureWithTexCoords(rect, _sprig,
                new Rect(flipX ? 1f : 0f, flipY ? 1f : 0f, flipX ? -1f : 1f, flipY ? -1f : 1f));
        }

        /// <summary>Folha solta, com a base no ponto dado e a ponta para o ângulo (0 = direita; positivo = horário).</summary>
        /// <param name="basePoint">Ponto da base.</param>
        /// <param name="length">Comprimento.</param>
        /// <param name="angleDegrees">Ângulo.</param>
        /// <param name="alpha">Opacidade.</param>
        public void DrawLeaf(Vector2 basePoint, float length, float angleDegrees, float alpha)
        {
            float height = length * _leaf.height / _leaf.width;
            Matrix4x4 saved = GUI.matrix;
            GuiTheme.RotateAroundGuiPivot(angleDegrees, basePoint);
            Color previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha * GuiTheme.PartAlpha);
            GUI.DrawTexture(new Rect(basePoint.x, basePoint.y - height * 0.5f, length, height), _leaf);
            GUI.color = previous;
            GUI.matrix = saved;
        }

        /// <summary>Moita florida que cresce de um canto de baixo (a arte nasce no canto inferior esquerdo).</summary>
        /// <param name="rect">Área.</param>
        /// <param name="variant">Qual moita (0 ou 1).</param>
        /// <param name="flipX">Espelhar para o canto direito.</param>
        /// <param name="alpha">Opacidade.</param>
        public void DrawBush(Rect rect, int variant, bool flipX, float alpha)
        {
            Color previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha * GuiTheme.PartAlpha);
            GUI.DrawTextureWithTexCoords(rect, _bushes[Mathf.Abs(variant) % _bushes.Length],
                new Rect(flipX ? 1f : 0f, 0f, flipX ? -1f : 1f, 1f));
            GUI.color = previous;
        }

        /// <summary>Destrói as texturas.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            foreach (Texture2D vine in _vines)
            {
                UnityEngine.Object.Destroy(vine);
            }

            foreach (Texture2D bush in _bushes)
            {
                UnityEngine.Object.Destroy(bush);
            }

            UnityEngine.Object.Destroy(_sprig);
            UnityEngine.Object.Destroy(_leaf);
            _disposed = true;
        }

        // ------------------------------------------------------------------ geração (pixel a pixel)

        private sealed class Canvas
        {
            private readonly Color32[] _pixels;

            public Canvas(int width, int height)
            {
                Width = width;
                Height = height;
                _pixels = new Color32[width * height];
            }

            public int Width { get; }

            public int Height { get; }

            public void Put(int x, int y, Color color)
            {
                if (x < 0 || y < 0 || x >= Width || y >= Height)
                {
                    return;
                }

                _pixels[y * Width + x] = color;
            }

            public Texture2D ToTexture()
            {
                var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                texture.SetPixels32(_pixels);
                texture.Apply();
                return texture;
            }
        }

        // Folha em losango alongado: sideX = lado (-1/+1), sideY = -1 cai para baixo, +1 sobe.
        private static void PutLeaf(Canvas canvas, int cx, int cy, int sideX, int sideY, int length, Color dark, Color light)
        {
            Color vein = Color.Lerp(dark, Color.black, 0.3f);

            for (int i = 1; i <= length; i++)
            {
                int px = cx + sideX * i;
                int py = cy + Mathf.RoundToInt(sideY * i * 0.45f);
                int thickness = Mathf.Max(1, Mathf.RoundToInt(Mathf.Sin(Mathf.PI * i / (length + 1f)) * 2.2f));

                for (int dy = -(thickness - 1); dy <= thickness - 1; dy++)
                {
                    Color color = dy == 0 && thickness > 1 ? vein : dy > 0 ? light : dark;
                    canvas.Put(px, py + dy, color);
                }
            }
        }

        private static void PutBloom(Canvas canvas, int x, int y, Color bloom)
        {
            canvas.Put(x, y, bloom);
            canvas.Put(x + 1, y, bloom);
            canvas.Put(x, y + 1, bloom);
            canvas.Put(x + 1, y + 1, Color.Lerp(bloom, Color.white, 0.5f));
        }

        private static Texture2D MakeVine(int width, int height, int seed, Color stem, Color dark, Color light, Color bloom)
        {
            var rng = new System.Random(seed);
            var canvas = new Canvas(width, height);
            float phase = (float)(rng.NextDouble() * Math.PI * 2.0);
            float frequency = 3.2f + (float)rng.NextDouble() * 2f;
            Color shade = Color.Lerp(stem, Color.black, 0.35f);
            int side = rng.Next(2) == 0 ? -1 : 1;
            int nextLeaf = height - 6;

            for (int y = height - 1; y >= 3; y--)
            {
                float t = (height - 1 - y) / (float)(height - 1);
                int x = Mathf.RoundToInt(width * 0.5f + Mathf.Sin(t * frequency + phase) * width * 0.20f * (0.35f + 0.65f * t));
                canvas.Put(x, y, stem);

                if (t < 0.8f)
                {
                    canvas.Put(x + 1, y, shade);
                }

                if (y <= nextLeaf)
                {
                    int length = 4 + rng.Next(4) - (t > 0.75f ? 1 : 0);
                    PutLeaf(canvas, x, y, side, -1, length, dark, light);

                    if (rng.NextDouble() < 0.2)
                    {
                        PutBloom(canvas, x + side * length, y - length / 2, bloom);
                    }

                    side = -side;
                    nextLeaf = y - 9 - rng.Next(3);
                }
            }

            return canvas.ToTexture();
        }

        private static Texture2D MakeSprig(int size, int seed, Color stem, Color dark, Color light, Color bloom)
        {
            var rng = new System.Random(seed);
            var canvas = new Canvas(size, size);
            Color shade = Color.Lerp(stem, Color.black, 0.35f);
            int top = size - 4;
            int left = 3;

            for (int x = 2; x < size - 2; x++)
            {
                int y = top + Mathf.RoundToInt(Mathf.Sin(x * 0.55f) * 1.2f);
                canvas.Put(x, y, stem);
                canvas.Put(x, y - 1, shade);

                if (x % 7 == 3)
                {
                    PutLeaf(canvas, x, y, 1, (x / 7) % 2 == 0 ? 1 : -1, 4 + rng.Next(2), dark, light);
                }
            }

            for (int y = size - 6; y >= 2; y--)
            {
                int x = left + Mathf.RoundToInt(Mathf.Sin(y * 0.55f) * 1.2f);
                canvas.Put(x, y, stem);
                canvas.Put(x + 1, y, shade);

                if (y % 7 == 2)
                {
                    PutLeaf(canvas, x, y, 1, -1, 4 + rng.Next(2), dark, light);
                }
            }

            // Leque de folhas no canto e uma flor.
            PutLeaf(canvas, left, top, 1, 1, 5, dark, light);
            PutLeaf(canvas, left, top, 1, -1, 5, dark, light);
            PutLeaf(canvas, left, top, 0, -1, 4, dark, light);
            PutBloom(canvas, left + 1, top + 2, bloom);
            return canvas.ToTexture();
        }

        private static Texture2D MakeLeaf(int width, int height, Color dark, Color light)
        {
            var canvas = new Canvas(width, height);
            int mid = height / 2;
            Color vein = Color.Lerp(dark, Color.black, 0.3f);

            for (int x = 1; x < width; x++)
            {
                int half = Mathf.Max(0, Mathf.RoundToInt(Mathf.Sin(Mathf.PI * x / width) * (height * 0.5f - 0.6f)));

                for (int dy = -half; dy <= half; dy++)
                {
                    Color color = dy == 0 ? vein : dy > 0 ? light : dark;
                    canvas.Put(x, mid + dy, color);
                }
            }

            return canvas.ToTexture();
        }

        private static Texture2D MakeBush(int width, int height, int seed, Color dark, Color light, Color bloom)
        {
            var rng = new System.Random(seed);
            var canvas = new Canvas(width, height);
            Color back = Color.Lerp(dark, Color.black, 0.2f);
            Color front = Color.Lerp(light, Color.white, 0.22f);

            for (int layer = 0; layer < 3; layer++)
            {
                Color body = layer == 0 ? back : layer == 1 ? dark : light;
                Color highlight = layer == 0 ? dark : layer == 1 ? light : front;
                int count = layer == 0 ? 170 : layer == 1 ? 150 : 130;

                for (int i = 0; i < count; i++)
                {
                    float x = (float)rng.NextDouble() * width;
                    float y = (float)rng.NextDouble() * height;
                    float distance = Mathf.Sqrt((x / width) * (x / width) + (y / height) * (y / height));

                    if (distance > 1f - layer * 0.08f || rng.NextDouble() > Math.Pow(1f - distance, 0.5))
                    {
                        continue;
                    }

                    int length = 4 + rng.Next(3) + (layer == 2 ? 0 : 1);
                    PutLeaf(canvas, (int)x, (int)y, rng.Next(2) == 0 ? -1 : 1, rng.Next(2) == 0 ? 1 : -1, length, body, highlight);
                }
            }

            for (int i = 0; i < 8; i++)
            {
                float x = (float)rng.NextDouble() * width * 0.8f;
                float y = (float)rng.NextDouble() * height * 0.8f;

                if (Mathf.Sqrt((x / width) * (x / width) + (y / height) * (y / height)) < 0.85f)
                {
                    PutBloom(canvas, (int)x, (int)y, bloom);
                }
            }

            return canvas.ToTexture();
        }
    }
}
