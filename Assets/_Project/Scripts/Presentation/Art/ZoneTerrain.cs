using System;
using UnityEngine;

namespace SovereignOfAshes.Presentation.Art
{
    /// <summary>
    /// Terreno em pixel art de cada anel do tabuleiro, para cada região parecer o que é:
    /// o Santuário é um piso de templo (mármore com filetes dourados), a Civilização é uma vila vista de cima
    /// (telhados, ruas de pedra e uma praça) e os Ermos são terra rachada, com brasas, pedras, galhos secos e ossos.
    /// Cada gerador devolve um bloco quadrado que repete sem emenda.
    /// </summary>
    internal static class ZoneTerrain
    {
        private static readonly Color TempleGold = new Color(0.93f, 0.78f, 0.36f);
        private static readonly Color LampLight = new Color(1.00f, 0.83f, 0.45f);
        private static readonly Color EmberGlow = new Color(1.00f, 0.42f, 0.12f);

        // Telhados da vila: terracota, ardósia, palha, musgo e telha escura.
        private static readonly Color[] RoofColors =
        {
            new Color(0.68f, 0.30f, 0.22f),
            new Color(0.34f, 0.46f, 0.64f),
            new Color(0.74f, 0.58f, 0.30f),
            new Color(0.34f, 0.54f, 0.38f),
            new Color(0.52f, 0.34f, 0.30f)
        };

        /// <summary>Terreno do anel (0 = Santuário, 1 = Civilização, 2 = Ermos).</summary>
        /// <param name="ring">Índice do anel.</param>
        /// <param name="size">Lado do bloco em pixels (múltiplo de 8; 64 recomendado).</param>
        /// <param name="dark">Tom escuro da paleta do anel.</param>
        /// <param name="mid">Tom médio.</param>
        /// <param name="light">Tom claro.</param>
        /// <param name="seed">Semente (o mesmo valor dá sempre o mesmo desenho).</param>
        /// <returns>Pixels do bloco, linha a linha de baixo para cima.</returns>
        public static Color[] Generate(int ring, int size, Color dark, Color mid, Color light, int seed)
        {
            switch (ring)
            {
                case 0: return Temple(size, dark, mid, light, seed);
                case 1: return Town(size, dark, mid, light, seed);
                default: return Wastes(size, dark, mid, light, seed);
            }
        }

        // ------------------------------------------------------------------ Santuário: piso de templo

        private static Color[] Temple(int size, Color dark, Color mid, Color light, int seed)
        {
            var random = new System.Random(seed);
            var pixels = new Color[size * size];
            int slab = size / 2;
            Color outline = Shade(dark, -0.55f);
            Color groove = Shade(mid, -0.32f);

            for (int sy = 0; sy < 2; sy++)
            {
                for (int sx = 0; sx < 2; sx++)
                {
                    bool bright = (sx + sy) % 2 == 0;
                    Color baseColor = Color.Lerp(mid, light, bright ? 0.5f : 0.15f);
                    int x0 = sx * slab;
                    int y0 = sy * slab;
                    float phase = (float)random.NextDouble() * 6.28f;
                    float slope = 0.5f + (float)random.NextDouble() * 0.5f;

                    for (int dy = 0; dy < slab; dy++)
                    {
                        for (int dx = 0; dx < slab; dx++)
                        {
                            Color color = baseColor;

                            // Veios de mármore: faixas suaves e levemente tortas.
                            float vein = Mathf.Sin(dx * 0.42f + dy * slope * 0.55f + phase + Mathf.Sin(dy * 0.33f + phase) * 1.6f);

                            if (vein > 0.94f)
                            {
                                color = Shade(color, 0.16f);
                            }
                            else if (vein < -0.96f)
                            {
                                color = Shade(color, -0.12f);
                            }

                            float grain = (float)random.NextDouble();

                            if (grain < 0.05f)
                            {
                                color = Shade(color, 0.08f);
                            }
                            else if (grain < 0.09f)
                            {
                                color = Shade(color, -0.07f);
                            }

                            // Mais luz no meio da laje e borda um pouco mais escura.
                            float nx = (dx - (slab - 1) * 0.5f) / (slab * 0.5f);
                            float ny = (dy - (slab - 1) * 0.5f) / (slab * 0.5f);
                            float edge = Mathf.Clamp01(Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny)));
                            Put(pixels, size, x0 + dx, y0 + dy, Shade(color, 0.08f * (1f - edge) - 0.06f * edge));
                        }
                    }

                    // Moldura: contorno escuro, filete dourado e sombra por dentro.
                    SquareRing(pixels, size, x0, y0, slab, 0, outline);
                    SquareRing(pixels, size, x0, y0, slab, 1, TempleGold);
                    SquareRing(pixels, size, x0, y0, slab, 2, groove);

                    int cx = x0 + slab / 2;
                    int cy = y0 + slab / 2;

                    if (bright)
                    {
                        Star(pixels, size, cx, cy, light, groove);
                    }
                    else
                    {
                        SunDisc(pixels, size, cx, cy, light, groove);
                    }

                    // Rebites dourados nos cantos.
                    foreach (int cornerX in new[] { x0 + 5, x0 + slab - 6 })
                    {
                        foreach (int cornerY in new[] { y0 + 5, y0 + slab - 6 })
                        {
                            Put(pixels, size, cornerX, cornerY, TempleGold);
                            Put(pixels, size, cornerX + 1, cornerY - 1, groove);
                        }
                    }
                }
            }

            return pixels;
        }

        private static void SquareRing(Color[] pixels, int size, int x0, int y0, int side, int inset, Color color)
        {
            for (int i = inset; i < side - inset; i++)
            {
                Put(pixels, size, x0 + i, y0 + inset, color);
                Put(pixels, size, x0 + i, y0 + side - 1 - inset, color);
                Put(pixels, size, x0 + inset, y0 + i, color);
                Put(pixels, size, x0 + side - 1 - inset, y0 + i, color);
            }
        }

        // Estrela de quatro pontas: losango dourado com braços.
        private static void Star(Color[] pixels, int size, int cx, int cy, Color light, Color groove)
        {
            Color lit = Shade(light, 0.2f);

            for (int dy = -9; dy <= 9; dy++)
            {
                for (int dx = -9; dx <= 9; dx++)
                {
                    int d = Mathf.Abs(dx) + Mathf.Abs(dy);
                    bool arm = dx == 0 || dy == 0;

                    if (d == 7)
                    {
                        Put(pixels, size, cx + dx, cy + dy, TempleGold);
                    }
                    else if (d == 6)
                    {
                        Put(pixels, size, cx + dx, cy + dy, groove);
                    }
                    else if (d <= 4)
                    {
                        Put(pixels, size, cx + dx, cy + dy, lit);
                    }
                    else if (arm && d <= 9)
                    {
                        Put(pixels, size, cx + dx, cy + dy, TempleGold);
                    }
                }
            }

            Put(pixels, size, cx, cy, TempleGold);
        }

        // Disco solar: anel dourado, miolo claro e pontinhos em volta.
        private static void SunDisc(Color[] pixels, int size, int cx, int cy, Color light, Color groove)
        {
            Color lit = Shade(light, 0.2f);

            for (int dy = -10; dy <= 10; dy++)
            {
                for (int dx = -10; dx <= 10; dx++)
                {
                    float r = Mathf.Sqrt(dx * dx + dy * dy);

                    if (r >= 7.3f && r <= 8.4f)
                    {
                        Put(pixels, size, cx + dx, cy + dy, TempleGold);
                    }
                    else if (r >= 6.3f && r < 7.3f)
                    {
                        Put(pixels, size, cx + dx, cy + dy, groove);
                    }
                    else if (r <= 4.6f)
                    {
                        Put(pixels, size, cx + dx, cy + dy, lit);
                    }
                }
            }

            for (int dy = -1; dy <= 0; dy++)
            {
                for (int dx = -1; dx <= 0; dx++)
                {
                    Put(pixels, size, cx + dx, cy + dy, TempleGold);
                }
            }

            for (int k = 0; k < 8; k++)
            {
                float angle = k * Mathf.PI / 4f;
                Put(pixels, size, cx + Mathf.RoundToInt(Mathf.Cos(angle) * 10f), cy + Mathf.RoundToInt(Mathf.Sin(angle) * 10f), TempleGold);
            }
        }

        // ------------------------------------------------------------------ Civilização: vila vista de cima

        private static Color[] Town(int size, Color dark, Color mid, Color light, int seed)
        {
            var random = new System.Random(seed);
            var pixels = new Color[size * size];
            var solid = new bool[size * size];
            Color street = Shade(mid, -0.28f);
            Color cobble = Color.Lerp(mid, light, 0.22f);
            Color mortar = Shade(street, -0.38f);

            // Ruas de pedrinhas, em fileiras desencontradas.
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int row = y / 4;
                    int shifted = x + (row % 2) * 2;
                    float tone = Hash(shifted / 4, row, seed);
                    Color color = Color.Lerp(street, cobble, 0.15f + tone * 0.55f);

                    if (shifted % 4 == 3 || y % 4 == 3)
                    {
                        color = mortar;
                    }

                    Put(pixels, size, x, y, color);
                }
            }

            // Quatro quadras: uma é a praça, as outras têm uma casa cada.
            int plaza = random.Next(4);
            int roofStart = random.Next(RoofColors.Length);

            for (int cell = 0; cell < 4; cell++)
            {
                int cellX = (cell % 2) * (size / 2);
                int cellY = (cell / 2) * (size / 2);

                if (cell == plaza)
                {
                    Plaza(pixels, solid, size, cellX + size / 4, cellY + size / 4, mid, light);
                    continue;
                }

                int w = 19 + random.Next(7);
                int h = 15 + random.Next(6);
                int x0 = cellX + 3 + random.Next(size / 2 - w - 5);
                int y0 = cellY + 3 + random.Next(size / 2 - h - 5);
                Color roof = Color.Lerp(RoofColors[(roofStart + cell * 2) % RoofColors.Length], light, 0.10f);
                House(pixels, solid, size, x0, y0, w, h, roof, light, random);
            }

            // Sombras das casas no chão (a luz vem de cima e da esquerda).
            var shadow = new bool[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    if (!solid[y * size + x])
                    {
                        continue;
                    }

                    foreach (int step in new[] { 1, 2 })
                    {
                        int sx = Wrap(x + step, size);
                        int sy = Wrap(y - step, size);

                        if (!solid[sy * size + sx])
                        {
                            shadow[sy * size + sx] = true;
                        }
                    }
                }
            }

            for (int i = 0; i < pixels.Length; i++)
            {
                if (shadow[i])
                {
                    pixels[i] = Shade(pixels[i], -0.38f);
                    pixels[i].a = 1f;
                }
            }

            // Lampiões acesos nas ruas.
            for (int lamp = 0; lamp < 5; lamp++)
            {
                for (int attempt = 0; attempt < 30; attempt++)
                {
                    int lx = random.Next(size);
                    int ly = random.Next(size);

                    if (!StreetAround(solid, size, lx, ly, 3))
                    {
                        continue;
                    }

                    Put(pixels, size, lx, ly + 1, Color.Lerp(Get(pixels, size, lx, ly + 1), LampLight, 0.4f));
                    Put(pixels, size, lx, ly - 1, Color.Lerp(Get(pixels, size, lx, ly - 1), LampLight, 0.4f));
                    Put(pixels, size, lx + 1, ly, Color.Lerp(Get(pixels, size, lx + 1, ly), LampLight, 0.4f));
                    Put(pixels, size, lx - 1, ly, Color.Lerp(Get(pixels, size, lx - 1, ly), LampLight, 0.4f));
                    Put(pixels, size, lx, ly, LampLight);
                    break;
                }
            }

            return pixels;
        }

        private static bool StreetAround(bool[] solid, int size, int x, int y, int radius)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    if (solid[Wrap(y + dy, size) * size + Wrap(x + dx, size)])
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        // Casa em visão 3/4 (como nos mapas de RPG): telhado de duas águas (fundo escuro, cumeeira, frente clara) e, embaixo,
        // a parede da frente com porta e janelas acesas. É o que faz o retângulo parecer uma casa e não uma caixa.
        private static void House(Color[] pixels, bool[] solid, int size, int x0, int y0, int w, int h, Color roof, Color light, System.Random random)
        {
            const int WallHeight = 5;
            Color outline = Shade(roof, -0.68f);
            Color front = Shade(roof, 0.14f);
            Color back = Shade(roof, -0.30f);
            Color ridge = Shade(roof, 0.58f);
            Color plaster = Color.Lerp(new Color(0.82f, 0.77f, 0.66f), light, 0.10f);
            Color plasterShade = Shade(plaster, -0.22f);
            int roofTop = h - 1;
            int ridgeAt = WallHeight + (roofTop - WallHeight) / 2 + 1;

            for (int dy = 0; dy < h; dy++)
            {
                for (int dx = 0; dx < w; dx++)
                {
                    bool sideEdge = dx == 0 || dx == w - 1;
                    Color color;

                    if (dy < WallHeight)
                    {
                        color = dy == 0 || sideEdge ? outline : dy == WallHeight - 1 ? plasterShade : plaster;
                    }
                    else if (dy == WallHeight || dy == roofTop || sideEdge)
                    {
                        color = outline;
                    }
                    else if (dy == ridgeAt)
                    {
                        color = ridge;
                    }
                    else
                    {
                        color = dy < ridgeAt ? front : back;
                        int distance = Mathf.Abs(dy - ridgeAt);

                        if (distance % 3 == 0)
                        {
                            color = Shade(color, -0.17f);
                        }
                        else if ((dx + (distance / 3) * 2) % 4 == 0)
                        {
                            color = Shade(color, -0.10f);
                        }
                    }

                    Put(pixels, size, x0 + dx, y0 + dy, color);
                    solid[Wrap(y0 + dy, size) * size + Wrap(x0 + dx, size)] = true;
                }
            }

            // Porta e janelas acesas na parede da frente.
            int doorX = x0 + w / 2 - 1 + random.Next(-2, 3);
            var door = new Color(0.28f, 0.17f, 0.10f);

            for (int dy = 1; dy <= 3; dy++)
            {
                for (int dx = 0; dx < 3; dx++)
                {
                    Put(pixels, size, doorX + dx, y0 + dy, door);
                }
            }

            Put(pixels, size, doorX + 2, y0 + 2, Shade(door, 0.6f));

            foreach (int windowX in new[] { x0 + 3, x0 + w - 5 })
            {
                if (windowX + 1 >= doorX - 1 && windowX <= doorX + 3)
                {
                    continue;
                }

                Put(pixels, size, windowX, y0 + 2, LampLight);
                Put(pixels, size, windowX + 1, y0 + 2, LampLight);
                Put(pixels, size, windowX, y0 + 3, Shade(LampLight, -0.18f));
                Put(pixels, size, windowX + 1, y0 + 3, Shade(LampLight, -0.18f));
            }

            // Chaminé na água de trás, com fumaça.
            if (random.NextDouble() < 0.65)
            {
                int chimneyX = x0 + 3 + random.Next(Mathf.Max(1, w - 9));
                int chimneyY = y0 + ridgeAt + 1 + random.Next(Mathf.Max(1, roofTop - 3 - ridgeAt));
                var brick = new Color(0.30f, 0.27f, 0.28f);

                for (int dy = 0; dy < 3; dy++)
                {
                    for (int dx = 0; dx < 3; dx++)
                    {
                        Put(pixels, size, chimneyX + dx, chimneyY + dy, dy == 2 ? Shade(brick, 0.25f) : brick);
                    }
                }

                Put(pixels, size, chimneyX + 1, chimneyY + 1, Shade(brick, -0.5f));
                Put(pixels, size, chimneyX + 2, chimneyY + 3, Color.Lerp(Get(pixels, size, chimneyX + 2, chimneyY + 3), Color.white, 0.55f));
                Put(pixels, size, chimneyX + 3, chimneyY + 5, Color.Lerp(Get(pixels, size, chimneyX + 3, chimneyY + 5), Color.white, 0.35f));
            }
        }

        // Praça quadrada de pedra, chafariz pequeno no meio e uma árvore em cada canto.
        private static void Plaza(Color[] pixels, bool[] solid, int size, int cx, int cy, Color mid, Color light)
        {
            var water = new Color(0.40f, 0.64f, 0.80f);
            Color stoneA = Color.Lerp(new Color(0.66f, 0.63f, 0.58f), light, 0.12f);
            Color stoneB = Shade(stoneA, -0.12f);
            Color edge = Shade(stoneA, -0.62f);

            for (int dy = -13; dy <= 13; dy++)
            {
                for (int dx = -13; dx <= 13; dx++)
                {
                    int ax = Mathf.Abs(dx);
                    int ay = Mathf.Abs(dy);
                    Color color;

                    if (Mathf.Max(ax, ay) == 13)
                    {
                        color = edge;
                    }
                    else if (Mathf.Max(ax, ay) == 12)
                    {
                        color = Shade(stoneA, 0.18f);
                    }
                    else
                    {
                        color = ((dx / 3 + dy / 3) & 1) == 0 ? stoneA : stoneB;
                    }

                    Put(pixels, size, cx + dx, cy + dy, color);
                    solid[Wrap(cy + dy, size) * size + Wrap(cx + dx, size)] = true;
                }
            }

            // Chafariz: borda de pedra clara e água com um brilho.
            for (int dy = -5; dy <= 5; dy++)
            {
                for (int dx = -5; dx <= 5; dx++)
                {
                    float d = Mathf.Sqrt(dx * dx + dy * dy);

                    if (d > 5.2f)
                    {
                        continue;
                    }

                    Color color = d > 3.7f ? Shade(light, 0.2f) : Shade(water, (dx + dy) % 3 == 0 ? 0.14f : -0.06f);
                    Put(pixels, size, cx + dx, cy + dy, color);
                }
            }

            Put(pixels, size, cx, cy + 1, Color.white);
            Put(pixels, size, cx + 1, cy, Shade(water, 0.6f));

            // Árvores redondas nos cantos da praça.
            var leaf = new Color(0.26f, 0.52f, 0.28f);

            foreach (int treeX in new[] { -8, 8 })
            {
                foreach (int treeY in new[] { -8, 8 })
                {
                    for (int dy = -3; dy <= 3; dy++)
                    {
                        for (int dx = -3; dx <= 3; dx++)
                        {
                            float d = Mathf.Sqrt(dx * dx + dy * dy);

                            if (d > 3.4f)
                            {
                                continue;
                            }

                            Color color = d > 2.5f ? Shade(leaf, -0.35f) : (dx + dy > 0 ? Shade(leaf, -0.12f) : Shade(leaf, 0.18f));
                            Put(pixels, size, cx + treeX + dx, cy + treeY + dy, color);
                        }
                    }
                }
            }
        }

        // ------------------------------------------------------------------ Ermos: terra rachada

        private static Color[] Wastes(int size, Color dark, Color mid, Color light, int seed)
        {
            var random = new System.Random(seed);
            var pixels = new Color[size * size];
            int cells = Mathf.Max(1, size / 4);
            var coarse = new float[cells * cells];

            for (int i = 0; i < coarse.Length; i++)
            {
                coarse[i] = (float)random.NextDouble();
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float value = coarse[(y / 4 % cells) * cells + (x / 4 % cells)] * 0.65f + (float)random.NextDouble() * 0.35f;
                    Color color = value < 0.38f ? dark : value < 0.80f ? Color.Lerp(dark, mid, 0.55f) : Color.Lerp(mid, light, 0.35f);
                    float grain = (float)random.NextDouble();

                    if (grain < 0.04f)
                    {
                        color = Shade(color, 0.22f);
                    }
                    else if (grain < 0.08f)
                    {
                        color = Shade(color, -0.25f);
                    }

                    Put(pixels, size, x, y, color);
                }
            }

            // Rachaduras que se ramificam; algumas brilham em brasa.
            Color crack = Shade(dark, -0.78f);

            for (int k = 0; k < 6; k++)
            {
                Crack(pixels, size, random, random.Next(size), random.Next(size), (float)random.NextDouble() * Mathf.PI * 2f,
                    size / 2 + random.Next(size / 2), 0, crack, k % 2 == 0);
            }

            // Pedras soltas.
            for (int i = 0; i < 6; i++)
            {
                Rock(pixels, size, random.Next(size), random.Next(size), 3 + random.Next(3), 2 + random.Next(3));
            }

            // Galhos secos.
            Color wood = new Color(0.32f, 0.22f, 0.15f);

            for (int i = 0; i < 3; i++)
            {
                int tx = random.Next(size);
                int ty = random.Next(size);

                for (int dy = 0; dy < 4; dy++)
                {
                    Put(pixels, size, tx, ty + dy, wood);
                }

                Put(pixels, size, tx - 1, ty + 3, wood);
                Put(pixels, size, tx - 2, ty + 4, Shade(wood, 0.25f));
                Put(pixels, size, tx + 1, ty + 2, wood);
                Put(pixels, size, tx + 2, ty + 3, Shade(wood, 0.25f));
            }

            // Uma caveira e alguns ossos: os Ermos são onde as orações morrem.
            Skull(pixels, size, random.Next(size), random.Next(size));

            for (int i = 0; i < 2; i++)
            {
                int bx = random.Next(size);
                int by = random.Next(size);
                Color bone = new Color(0.80f, 0.76f, 0.66f);

                for (int s = 0; s < 5; s++)
                {
                    Put(pixels, size, bx + s, by + s / 2, bone);
                }

                Put(pixels, size, bx - 1, by + 1, bone);
                Put(pixels, size, bx + 5, by + 2, bone);
            }

            // Fagulhas soltas.
            for (int i = 0; i < size / 3; i++)
            {
                Put(pixels, size, random.Next(size), random.Next(size), Color.Lerp(EmberGlow, Color.black, 0.2f + (float)random.NextDouble() * 0.4f));
            }

            return pixels;
        }

        private static void Crack(Color[] pixels, int size, System.Random random, float x, float y, float angle, int length, int depth, Color crack, bool glowing)
        {
            int emberRun = 0;

            for (int i = 0; i < length; i++)
            {
                angle += ((float)random.NextDouble() - 0.5f) * 0.7f;
                x += Mathf.Cos(angle);
                y += Mathf.Sin(angle);
                int px = Mathf.RoundToInt(x);
                int py = Mathf.RoundToInt(y);
                Put(pixels, size, px, py, crack);

                if (depth == 0 && random.NextDouble() < 0.5)
                {
                    Put(pixels, size, px + 1, py, crack);
                }

                if (glowing)
                {
                    if (emberRun <= 0 && random.NextDouble() < 0.12)
                    {
                        emberRun = 4 + random.Next(8);
                    }

                    if (emberRun > 0)
                    {
                        Put(pixels, size, px, py, EmberGlow);
                        Put(pixels, size, px, py + 1, Color.Lerp(Get(pixels, size, px, py + 1), EmberGlow, 0.30f));
                        Put(pixels, size, px, py - 1, Color.Lerp(Get(pixels, size, px, py - 1), EmberGlow, 0.30f));
                        emberRun--;
                    }
                }

                if (depth < 2 && length > 8 && random.NextDouble() < 0.05)
                {
                    float turn = (random.Next(2) == 0 ? 1f : -1f) * (0.6f + (float)random.NextDouble() * 0.6f);
                    Crack(pixels, size, random, x, y, angle + turn, length / 2, depth + 1, crack, glowing);
                }
            }
        }

        private static void Rock(Color[] pixels, int size, int x0, int y0, int w, int h)
        {
            var body = new Color(0.36f, 0.29f, 0.27f);

            for (int dy = 0; dy < h; dy++)
            {
                for (int dx = 0; dx < w; dx++)
                {
                    if ((dx == 0 || dx == w - 1) && (dy == 0 || dy == h - 1))
                    {
                        continue;
                    }

                    Color color = body;

                    if (dy == h - 1)
                    {
                        color = Shade(body, 0.35f);
                    }
                    else if (dy == 0 || dx == w - 1)
                    {
                        color = Shade(body, -0.35f);
                    }

                    Put(pixels, size, x0 + dx, y0 + dy, color);
                }
            }

            for (int dx = 1; dx <= w; dx++)
            {
                Put(pixels, size, x0 + dx, y0 - 1, Shade(Get(pixels, size, x0 + dx, y0 - 1), -0.4f));
            }
        }

        private static void Skull(Color[] pixels, int size, int x0, int y0)
        {
            string[] rows =
            {
                " xxx ",
                "xxxxx",
                "x.x.x",
                "xxxxx",
                " x.x "
            };
            var bone = new Color(0.84f, 0.80f, 0.70f);
            var socket = new Color(0.08f, 0.05f, 0.05f);

            for (int row = 0; row < rows.Length; row++)
            {
                for (int col = 0; col < rows[row].Length; col++)
                {
                    char symbol = rows[row][col];

                    if (symbol == ' ')
                    {
                        continue;
                    }

                    Put(pixels, size, x0 + col, y0 + (rows.Length - 1 - row), symbol == 'x' ? bone : socket);
                }
            }
        }

        // ------------------------------------------------------------------ auxiliares

        private static Color Shade(Color color, float amount) =>
            amount >= 0f ? Color.Lerp(color, Color.white, amount) : Color.Lerp(color, Color.black, -amount);

        private static int Wrap(int value, int size) => ((value % size) + size) % size;

        private static void Put(Color[] pixels, int size, int x, int y, Color color)
        {
            color.a = 1f;
            pixels[Wrap(y, size) * size + Wrap(x, size)] = color;
        }

        private static Color Get(Color[] pixels, int size, int x, int y) => pixels[Wrap(y, size) * size + Wrap(x, size)];

        private static float Hash(int a, int b, int seed)
        {
            unchecked
            {
                int h = a * 73856093 ^ b * 19349663 ^ seed * 83492791;
                h ^= h >> 13;
                h *= 1274126177;
                h ^= h >> 16;
                return (h & 0xFFFF) / 65535f;
            }
        }
    }
}
