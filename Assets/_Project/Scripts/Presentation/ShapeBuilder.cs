using System.Collections.Generic;
using UnityEngine;

namespace SovereignOfAshes.Presentation
{
    /// <summary>
    /// Montador de malhas 2D coloridas por vértice: arcos, barras, losangos, raios e folhas.
    /// Os enfeites do tabuleiro (aros, rebites, sol do Núcleo, guirlanda) são feitos com ele, sem texturas.
    /// </summary>
    internal sealed class ShapeBuilder
    {
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Color> _colors = new List<Color>();
        private readonly List<Vector2> _uvs = new List<Vector2>();
        private readonly List<int> _triangles = new List<int>();

        /// <summary>Quantidade de vértices acumulados.</summary>
        public int VertexCount => _vertices.Count;

        /// <summary>Quadrado de lado 1 centrado na origem, com UV de 0 a 1 (usado pelas texturas de brilho).</summary>
        /// <returns>Malha nova.</returns>
        public static Mesh UnitQuad()
        {
            var mesh = new Mesh { name = "Quadrado" };
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(0.5f, -0.5f, 0f)
            };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
            mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Ponto em coordenadas polares (ângulo em graus, anti-horário a partir do eixo X).</summary>
        /// <param name="radius">Raio.</param>
        /// <param name="angleDegrees">Ângulo.</param>
        /// <returns>Ponto.</returns>
        public static Vector2 Polar(float radius, float angleDegrees)
        {
            float angle = angleDegrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);
        }

        /// <summary>Faixa em arco com uma só cor.</summary>
        public void AddArc(float innerRadius, float outerRadius, float startDegrees, float spanDegrees, int segments, Color color)
        {
            AddArcGradient(innerRadius, outerRadius, startDegrees, spanDegrees, segments, color, color);
        }

        /// <summary>Faixa em arco com degradê entre a borda interna e a externa.</summary>
        public void AddArcGradient(float innerRadius, float outerRadius, float startDegrees, float spanDegrees, int segments, Color innerColor, Color outerColor)
        {
            segments = Mathf.Max(1, segments);
            int first = _vertices.Count;

            for (int i = 0; i <= segments; i++)
            {
                float angle = startDegrees + spanDegrees * i / segments;
                AddVertex(Polar(innerRadius, angle), innerColor);
                AddVertex(Polar(outerRadius, angle), outerColor);
            }

            for (int i = 0; i < segments; i++)
            {
                int v = first + i * 2;
                AddTriangle(v, v + 1, v + 2);
                AddTriangle(v + 2, v + 1, v + 3);
            }
        }

        /// <summary>Barra ao longo de um raio, opcionalmente deslocada de lado (paralela ao raio).</summary>
        public void AddRadialBar(float fromRadius, float toRadius, float angleDegrees, float halfWidth, Color color, float lateralOffset = 0f)
        {
            float angle = angleDegrees * Mathf.Deg2Rad;
            var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            var perp = new Vector2(-dir.y, dir.x);
            Vector2 shift = perp * lateralOffset;
            Vector2 side = perp * halfWidth;
            AddQuad(dir * fromRadius + shift - side, dir * fromRadius + shift + side, dir * toRadius + shift + side, dir * toRadius + shift - side, color);
        }

        /// <summary>Segmento de reta com espessura.</summary>
        public void AddLine(Vector2 from, Vector2 to, float halfWidth, Color color)
        {
            Vector2 delta = to - from;

            if (delta.sqrMagnitude < 1e-10f)
            {
                return;
            }

            Vector2 side = new Vector2(-delta.y, delta.x).normalized * halfWidth;
            AddQuad(from - side, from + side, to + side, to - side, color);
        }

        /// <summary>Losango "lapidado": o centro mais claro que as pontas dá um brilho de gema.</summary>
        /// <param name="center">Centro.</param>
        /// <param name="radius">Meia largura.</param>
        /// <param name="angleDegrees">Direção da ponta de cima.</param>
        /// <param name="edgeColor">Cor das pontas.</param>
        /// <param name="centerColor">Cor do centro.</param>
        /// <param name="stretch">Alongamento ao longo da direção (1 = losango regular).</param>
        public void AddGem(Vector2 center, float radius, float angleDegrees, Color edgeColor, Color centerColor, float stretch = 1f)
        {
            float angle = angleDegrees * Mathf.Deg2Rad;
            var along = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius * stretch;
            var across = new Vector2(-along.y, along.x) / Mathf.Max(0.01f, stretch);
            int first = _vertices.Count;
            AddVertex(center, centerColor);
            AddVertex(center + along, edgeColor);
            AddVertex(center + across, edgeColor);
            AddVertex(center - along, edgeColor);
            AddVertex(center - across, edgeColor);
            AddTriangle(first, first + 1, first + 2);
            AddTriangle(first, first + 2, first + 3);
            AddTriangle(first, first + 3, first + 4);
            AddTriangle(first, first + 4, first + 1);
        }

        /// <summary>Raio de luz afunilado ao longo de um ângulo.</summary>
        public void AddRay(float angleDegrees, float fromRadius, float toRadius, float baseHalfWidth, Color baseColor, Color tipColor)
        {
            float angle = angleDegrees * Mathf.Deg2Rad;
            var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            var perp = new Vector2(-dir.y, dir.x) * baseHalfWidth;
            int first = _vertices.Count;
            AddVertex(dir * fromRadius - perp, baseColor);
            AddVertex(dir * fromRadius + perp, baseColor);
            AddVertex(dir * toRadius, tipColor);
            AddTriangle(first, first + 1, first + 2);
        }

        /// <summary>Folha em losango alongado: base escura, lado claro, lado escuro e ponta.</summary>
        /// <param name="basePoint">Onde a folha nasce.</param>
        /// <param name="angleDegrees">Direção da ponta.</param>
        /// <param name="length">Comprimento.</param>
        /// <param name="width">Largura máxima.</param>
        /// <param name="baseColor">Cor da base.</param>
        /// <param name="lightSide">Cor do lado iluminado.</param>
        /// <param name="darkSide">Cor do lado na sombra.</param>
        /// <param name="tipColor">Cor da ponta.</param>
        public void AddLeaf(Vector2 basePoint, float angleDegrees, float length, float width, Color baseColor, Color lightSide, Color darkSide, Color tipColor)
        {
            float angle = angleDegrees * Mathf.Deg2Rad;
            var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            var perp = new Vector2(-dir.y, dir.x);
            int first = _vertices.Count;
            AddVertex(basePoint, baseColor);
            AddVertex(basePoint + dir * length * 0.42f + perp * width * 0.5f, lightSide);
            AddVertex(basePoint + dir * length, tipColor);
            AddVertex(basePoint + dir * length * 0.42f - perp * width * 0.5f, darkSide);
            AddTriangle(first, first + 1, first + 2);
            AddTriangle(first, first + 2, first + 3);
        }

        /// <summary>Gera a malha.</summary>
        /// <param name="name">Nome da malha.</param>
        /// <returns>Malha nova (quem chama destrói).</returns>
        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.vertices = _vertices.ToArray();
            mesh.colors = _colors.ToArray();
            mesh.uv = _uvs.ToArray();
            mesh.triangles = _triangles.ToArray();
            mesh.RecalculateBounds();
            return mesh;
        }

        private void AddQuad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
        {
            int first = _vertices.Count;
            AddVertex(a, color);
            AddVertex(b, color);
            AddVertex(c, color);
            AddVertex(d, color);
            AddTriangle(first, first + 1, first + 2);
            AddTriangle(first, first + 2, first + 3);
        }

        private void AddVertex(Vector2 position, Color color)
        {
            _vertices.Add(new Vector3(position.x, position.y, 0f));
            _colors.Add(color);
            _uvs.Add(Vector2.zero);
        }

        private void AddTriangle(int a, int b, int c)
        {
            _triangles.Add(a);
            _triangles.Add(b);
            _triangles.Add(c);
        }
    }
}
