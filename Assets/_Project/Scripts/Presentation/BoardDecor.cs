using System;
using System.Collections.Generic;
using UnityEngine;

namespace SovereignOfAshes.Presentation
{
    /// <summary>
    /// Enfeites do tabuleiro, todos gerados por código: aros de metal com rebites e brilho entre os anéis,
    /// molduras e rebites em cada placa, raios entre posições alinhadas, uma faixa de runas e um sol que giram devagar,
    /// uma guirlanda de folhas em volta, sombra sob o tabuleiro e um halo pulsante sobre o Núcleo.
    /// São decoração: nada aqui afeta as regras.
    /// </summary>
    public sealed class BoardDecor : IDisposable
    {
        private const float RuneBandGap = 0.10f;
        private const float FrameDepth = -0.01f;
        private const float DecorDepth = -0.02f;
        private const float RimDepth = -0.03f;
        private const float HaloDepth = -0.04f;
        private const float GarlandDepth = -0.045f;
        private const float ShadowDepth = 0.2f;
        private const int RimSegments = 144;

        private static Color Gold => GuiTheme.Gold;
        private static Color Bronze => Color.Lerp(GuiTheme.Bronze, GuiTheme.Gold, 0.3f);

        private readonly BoardLayout _layout;
        private readonly GameObject _root;
        private readonly Transform _runeBand;
        private readonly Transform _sunburst;
        private readonly Transform _garland;
        private readonly Transform _halo;
        private readonly Material _haloMaterial;
        private readonly Material _rimGlowMaterial;
        private readonly List<Mesh> _meshes = new List<Mesh>();
        private readonly List<Material> _materials = new List<Material>();
        private readonly float _haloBaseScale;
        private bool _disposed;

        /// <summary>
        /// Cria os enfeites.
        /// </summary>
        /// <param name="layout">Geometria do tabuleiro.</param>
        /// <param name="parent">Pai na hierarquia.</param>
        /// <param name="glow">Textura de brilho radial (alfa em gradiente); sem ela, sombra e halo não são desenhados.</param>
        /// <exception cref="ArgumentNullException">Se <paramref name="layout"/> for nulo.</exception>
        public BoardDecor(BoardLayout layout, Transform parent, Texture2D glow)
        {
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _root = new GameObject("Enfeites (gerado)");
            _root.transform.SetParent(parent, false);

            float outer = layout.OuterEdge;

            if (glow != null)
            {
                Transform shadow = CreateGlow("Sombra", glow, new Color(0f, 0f, 0f, 0.75f), (outer + 1.5f) * 2f, ShadowDepth, out _);
                shadow.SetParent(_root.transform, false);

                _haloBaseScale = (layout.CoreRadius + layout.RingWidth * 1.5f) * 2f;
                _halo = CreateGlow("Halo do Núcleo", glow, GuiTheme.Alpha(GuiTheme.HaloColor, 0f), _haloBaseScale, HaloDepth, out _haloMaterial);
                _halo.SetParent(_root.transform, false);
            }

            // Raios fixos no mundo: o alinhamento radial depende só da posição angular, não da placa.
            var spokes = new ShapeBuilder();

            for (int position = 0; position < layout.SectorsPerRing; position++)
            {
                spokes.AddRadialBar(layout.CoreRadius, outer, layout.GetAngleDegrees(position), 0.03f, new Color(Gold.r, Gold.g, Gold.b, 0.16f));
            }

            AddPiece("Raios", spokes, DecorDepth);

            // Aros de metal (com rebites) e o brilho que respira em volta deles.
            var rims = new ShapeBuilder();
            var glows = new ShapeBuilder();
            AddRim(rims, glows, layout, layout.CoreRadius + layout.RingGap * 0.5f, 0.04f, 0.06f, 0.10f, 0.055f, false);

            for (int ring = 0; ring < layout.RingCount - 1; ring++)
            {
                float middle = (layout.GetOuterRadius(ring) + layout.GetInnerRadius(ring + 1)) * 0.5f;
                AddRim(rims, glows, layout, middle, 0.05f, 0.10f, 0.10f, 0.065f, false);
            }

            AddRim(rims, glows, layout, outer + 0.03f, 0.065f, 0.12f, 0.26f, 0.085f, true);
            _rimGlowMaterial = CreateMaterial(null);
            AddPiece("Brilho dos aros", glows, DecorDepth, null, _rimGlowMaterial);
            AddPiece("Aros", rims, RimDepth);

            // Faixa de runas (traços longos e curtos) que gira devagar.
            var runes = new ShapeBuilder();
            int dashes = layout.SectorsPerRing * 8;
            float step = 360f / dashes;

            for (int i = 0; i < dashes; i++)
            {
                bool major = i % 4 == 0;
                float inner = outer + RuneBandGap;
                runes.AddArc(inner, inner + (major ? 0.16f : 0.08f), i * step, major ? step * 0.55f : step * 0.3f, 3,
                    new Color(Gold.r, Gold.g, Gold.b, major ? 0.6f : 0.32f));
            }

            _runeBand = AddPiece("Faixa de runas", runes, DecorDepth);

            _sunburst = AddPiece("Sol do Núcleo", BuildSunburst(layout), DecorDepth);
            _garland = AddPiece("Guirlanda", BuildGarland(layout), GarlandDepth);
        }

        /// <summary>
        /// Liga a folhagem (a guirlanda em volta do tabuleiro).
        /// </summary>
        /// <param name="visible">Se a guirlanda aparece.</param>
        public void SetFoliageVisible(bool visible)
        {
            if (_garland != null && _garland.gameObject.activeSelf != visible)
            {
                _garland.gameObject.SetActive(visible);
            }
        }

        /// <summary>
        /// Coloca a moldura (linhas embutidas e rebites) nas placas de um anel. A moldura é filha do pai do anel e gira junto com ele.
        /// </summary>
        /// <param name="ring">Índice do anel.</param>
        /// <param name="ringRoot">Objeto que gira com o anel.</param>
        /// <param name="gapDegrees">Folga angular entre placas.</param>
        public void AttachRingFrame(int ring, Transform ringRoot, float gapDegrees)
        {
            var frame = new ShapeBuilder();
            (Color Dark, Color Mid, Color Light) colors = GuiTheme.RingColors(ring);
            Color line = Color.Lerp(colors.Light, Color.white, 0.25f);
            line.a = 0.5f;
            var shade = new Color(0f, 0f, 0f, 0.5f);
            Color rivetEdge = new Color(Bronze.r, Bronze.g, Bronze.b, 1f);
            Color rivetCenter = Color.Lerp(Gold, Color.white, 0.6f);

            if (ring == 0)
            {
                // Santuário: filetes e rebites de ouro.
                line = new Color(0.93f, 0.78f, 0.36f, 0.6f);
                rivetEdge = new Color(0.80f, 0.62f, 0.24f);
                rivetCenter = new Color(1f, 0.96f, 0.78f);
            }
            else if (ring == _layout.RingCount - 1)
            {
                // Ermos: ferro escuro com uma brasa no meio.
                line = new Color(0.85f, 0.35f, 0.22f, 0.40f);
                rivetEdge = new Color(0.22f, 0.19f, 0.19f);
                rivetCenter = new Color(1f, 0.55f, 0.22f);
            }

            float innerRadius = _layout.GetInnerRadius(ring);
            float outerRadius = _layout.GetOuterRadius(ring);
            float half = (_layout.StepDegrees - gapDegrees) * 0.5f;

            for (int plate = 0; plate < _layout.SectorsPerRing; plate++)
            {
                float center = _layout.GetAngleDegrees(plate);
                AddPlateOutline(frame, innerRadius, outerRadius, center, half, 0f, 0.03f, shade);
                AddPlateOutline(frame, innerRadius, outerRadius, center, half, 0.055f, 0.017f, line);

                // Rebites nos quatro cantos.
                foreach (float radius in new[] { innerRadius + 0.115f, outerRadius - 0.115f })
                {
                    float offset = 0.115f / radius * Mathf.Rad2Deg;

                    foreach (float side in new[] { -1f, 1f })
                    {
                        Vector2 point = ShapeBuilder.Polar(radius, center + side * (half - offset));
                        frame.AddGem(point, 0.04f, center, new Color(0f, 0f, 0f, 0.7f), new Color(0f, 0f, 0f, 0.7f));
                        frame.AddGem(point, 0.027f, center, rivetEdge, rivetCenter);
                    }
                }
            }

            AddPiece("Molduras", frame, FrameDepth, ringRoot);
        }

        /// <summary>
        /// Anima os enfeites.
        /// </summary>
        /// <param name="time">Tempo em segundos.</param>
        /// <param name="coreHealth01">Vida do Núcleo em [0, 1] (o halo fica mais fraco e vermelho quando ele está ferido).</param>
        public void Animate(float time, float coreHealth01)
        {
            if (_runeBand != null)
            {
                _runeBand.localRotation = Quaternion.Euler(0f, 0f, time * 1.8f);
            }

            if (_sunburst != null)
            {
                _sunburst.localRotation = Quaternion.Euler(0f, 0f, -time * 4f);
            }

            if (_garland != null && _garland.gameObject.activeSelf)
            {
                // A guirlanda balança de leve, como se houvesse vento.
                _garland.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 0.7f) * 0.35f);
            }

            if (_rimGlowMaterial != null)
            {
                _rimGlowMaterial.color = new Color(1f, 1f, 1f, 0.62f + 0.38f * Mathf.Sin(time * 1.3f));
            }

            if (_halo != null)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(time * 2.4f);
                float health = Mathf.Clamp01(coreHealth01);
                Color tint = Color.Lerp(new Color(0.9f, 0.15f, 0.1f), GuiTheme.HaloColor, health);
                tint.a = (0.20f + 0.16f * pulse) * (0.4f + 0.6f * health);
                _haloMaterial.color = tint;
                float scale = _haloBaseScale * (1f + 0.06f * pulse);
                _halo.localScale = new Vector3(scale, scale, 1f);
            }
        }

        /// <summary>Destrói objetos, malhas e materiais criados.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            foreach (Mesh mesh in _meshes)
            {
                UnityEngine.Object.Destroy(mesh);
            }

            foreach (Material material in _materials)
            {
                UnityEngine.Object.Destroy(material);
            }

            UnityEngine.Object.Destroy(_root);
            _disposed = true;
        }

        // ------------------------------------------------------------------ peças

        private static void AddRim(ShapeBuilder rims, ShapeBuilder glows, BoardLayout layout, float radius, float halfWidth,
            float glowInward, float glowOutward, float studRadius, bool cardinalGems)
        {
            Color mid = Bronze;
            Color shine = Color.Lerp(Gold, Color.white, 0.35f);
            Color dark = Color.Lerp(mid, Color.black, 0.6f);
            Color bright = Color.Lerp(mid, shine, 0.65f);
            var pit = new Color(0f, 0f, 0f, 0.85f);

            // Cilindro de metal: bordas escuras e meio brilhante.
            rims.AddArc(radius - halfWidth - 0.014f, radius + halfWidth + 0.014f, 0f, 360f, RimSegments, pit);
            rims.AddArcGradient(radius - halfWidth, radius, 0f, 360f, RimSegments, dark, bright);
            rims.AddArcGradient(radius, radius + halfWidth, 0f, 360f, RimSegments, bright, dark);

            for (int i = 0; i < layout.SectorsPerRing; i++)
            {
                float angle = layout.GetAngleDegrees(i);
                Vector2 point = ShapeBuilder.Polar(radius, angle);
                bool big = cardinalGems && i % 3 == 0;
                float size = big ? studRadius * 1.55f : studRadius;
                rims.AddGem(point, size + 0.022f, angle, pit, pit);
                rims.AddGem(point, size, angle, big ? Gold : mid, big ? Color.white : shine);
            }

            if (glowOutward > 0f)
            {
                float from = radius + halfWidth + 0.014f;
                glows.AddArcGradient(from, from + glowOutward, 0f, 360f, RimSegments, GuiTheme.Alpha(shine, 0.32f), GuiTheme.Alpha(shine, 0f));
            }

            if (glowInward > 0f)
            {
                float to = radius - halfWidth - 0.014f;
                glows.AddArcGradient(to - glowInward, to, 0f, 360f, RimSegments, GuiTheme.Alpha(shine, 0f), GuiTheme.Alpha(shine, 0.32f));
            }
        }

        private static void AddPlateOutline(ShapeBuilder builder, float innerRadius, float outerRadius, float centerDegrees, float halfSpan,
            float inset, float thickness, Color color)
        {
            float radiusOuter = outerRadius - inset;
            float radiusInner = innerRadius + inset;
            float cornerOuter = inset / radiusOuter * Mathf.Rad2Deg;
            float cornerInner = inset / radiusInner * Mathf.Rad2Deg;

            // Arcos (borda externa e interna).
            builder.AddArc(radiusOuter - thickness, radiusOuter, centerDegrees - halfSpan + cornerOuter, (halfSpan - cornerOuter) * 2f, 10, color);
            builder.AddArc(radiusInner, radiusInner + thickness, centerDegrees - halfSpan + cornerInner, (halfSpan - cornerInner) * 2f, 10, color);

            // Laterais (retas ao longo do raio, deslocadas para dentro da placa).
            float lateral = inset + thickness * 0.5f;
            builder.AddRadialBar(radiusInner, radiusOuter, centerDegrees - halfSpan, thickness * 0.5f, color, lateral);
            builder.AddRadialBar(radiusInner, radiusOuter, centerDegrees + halfSpan, thickness * 0.5f, color, -lateral);
        }

        private static ShapeBuilder BuildSunburst(BoardLayout layout)
        {
            var sun = new ShapeBuilder();
            Color shine = Color.Lerp(Gold, Color.white, 0.35f);
            float reach = layout.CoreRadius;
            const int Rays = 16;

            for (int i = 0; i < Rays; i++)
            {
                bool major = i % 2 == 0;
                sun.AddRay(90f + i * 360f / Rays, reach * 0.22f, reach * (major ? 0.95f : 0.68f), reach * (major ? 0.085f : 0.055f),
                    GuiTheme.Alpha(shine, major ? 0.55f : 0.34f), GuiTheme.Alpha(shine, 0f));
            }

            sun.AddArc(reach * 0.56f, reach * 0.585f, 0f, 360f, 64, GuiTheme.Alpha(Gold, 0.32f));
            sun.AddArc(reach * 0.86f, reach * 0.875f, 0f, 360f, 64, GuiTheme.Alpha(Gold, 0.24f));
            return sun;
        }

        private static ShapeBuilder BuildGarland(BoardLayout layout)
        {
            var random = new System.Random(7);
            var garland = new ShapeBuilder();
            Color stem = GuiTheme.FoliageStem;
            Color dark = GuiTheme.FoliageDark;
            Color light = GuiTheme.FoliageLight;
            Color bloom = GuiTheme.FoliageBloom;
            float baseRadius = layout.OuterEdge + 0.11f;

            // Frequências inteiras: a curva fecha sem emenda ao completar a volta.
            float Wobble(float degrees, float phase)
            {
                float angle = degrees * Mathf.Deg2Rad;
                return baseRadius + 0.032f * Mathf.Sin(angle * 14f + phase) + 0.014f * Mathf.Sin(angle * 31f + 1.3f + phase);
            }

            // Dois caules que se cruzam, como uma trepadeira trançada.
            const int StemSteps = 288;
            Color stemShade = Color.Lerp(stem, Color.black, 0.35f);

            for (int strand = 0; strand < 2; strand++)
            {
                float phase = strand * Mathf.PI;
                Vector2 previous = ShapeBuilder.Polar(Wobble(0f, phase), 0f);

                for (int i = 1; i <= StemSteps; i++)
                {
                    float degrees = i * 360f / StemSteps;
                    Vector2 point = ShapeBuilder.Polar(Wobble(degrees, phase), degrees);
                    garland.AddLine(previous, point, strand == 0 ? 0.017f : 0.012f, strand == 0 ? stem : stemShade);
                    previous = point;
                }
            }

            const int Nodes = 108;

            for (int i = 0; i < Nodes; i++)
            {
                float degrees = (i + (float)random.NextDouble() * 0.5f) * 360f / Nodes;
                float tilt = (28f + (float)random.NextDouble() * 24f) * (i % 2 == 0 ? 1f : -1f);
                Vector2 origin = ShapeBuilder.Polar(Wobble(degrees, 0f), degrees);

                for (int side = 0; side < 2; side++)
                {
                    bool outward = side == 0;
                    float direction = degrees + (outward ? 0f : 180f) + (outward ? tilt : -tilt);
                    float length = (outward ? 0.24f : 0.17f) + (float)random.NextDouble() * 0.09f;
                    float width = length * (0.40f + (float)random.NextDouble() * 0.12f);
                    float mix = (float)random.NextDouble();
                    Color body = Color.Lerp(dark, light, 0.25f + 0.55f * mix);
                    garland.AddLeaf(origin, direction, length, width,
                        Color.Lerp(dark, Color.black, 0.35f), body, Color.Lerp(body, dark, 0.55f), Color.Lerp(body, light, 0.5f));
                }
            }

            // Florzinhas a cada 30 graus.
            for (int i = 0; i < 12; i++)
            {
                float degrees = 15f + i * 30f;
                Vector2 center = ShapeBuilder.Polar(Wobble(degrees, 0f) + 0.07f, degrees);
                Color petalShade = Color.Lerp(bloom, dark, 0.45f);

                for (int petal = 0; petal < 5; petal++)
                {
                    garland.AddLeaf(center, degrees + petal * 72f, 0.115f, 0.085f, petalShade, bloom, Color.Lerp(bloom, petalShade, 0.5f), Color.Lerp(bloom, Color.white, 0.4f));
                }

                garland.AddGem(center, 0.03f, degrees, Gold, Color.Lerp(Gold, Color.white, 0.7f));
            }

            return garland;
        }

        private Transform AddPiece(string name, ShapeBuilder builder, float depth, Transform parent = null, Material material = null)
        {
            Mesh mesh = builder.ToMesh(name);
            _meshes.Add(mesh);
            var piece = new GameObject(name);
            piece.transform.SetParent(parent != null ? parent : _root.transform, false);
            piece.transform.localPosition = new Vector3(0f, 0f, depth);
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            piece.AddComponent<MeshRenderer>().sharedMaterial = material != null ? material : CreateMaterial(null);
            return piece.transform;
        }

        private Transform CreateGlow(string name, Texture2D glow, Color color, float diameter, float depth, out Material material)
        {
            var piece = new GameObject(name);
            piece.transform.localPosition = new Vector3(0f, 0f, depth);
            piece.transform.localScale = new Vector3(diameter, diameter, 1f);
            Mesh mesh = ShapeBuilder.UnitQuad();
            _meshes.Add(mesh);
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            material = CreateMaterial(glow);
            material.color = color;
            piece.AddComponent<MeshRenderer>().sharedMaterial = material;
            return piece.transform;
        }

        private Material CreateMaterial(Texture2D texture)
        {
            Shader shader = Shader.Find("Sprites/Default");

            if (shader == null)
            {
                shader = Shader.Find("Unlit/Texture");
            }

            if (shader == null)
            {
                shader = Shader.Find("Hidden/Internal-Colored");
            }

            var material = new Material(shader);

            if (texture != null)
            {
                material.mainTexture = texture;
            }

            if (material.HasProperty("_Cull"))
            {
                material.SetFloat("_Cull", 0f);
            }

            _materials.Add(material);
            return material;
        }
    }
}
