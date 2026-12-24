using System;
using System.Collections.Generic;

using UnityEngine;

namespace PaperFly.RenderKit.Validation.Lods
{
    /// <summary>
    /// Поверхность одного уровня LOD: треугольники всех его мешей в координатах модели.
    /// </summary>
    /// <remarks>
    /// Меши читаются в конструкторе, в основном потоке. Дальше поверхность ничего не берёт из Unity, поэтому расстояния
    /// считаются в нескольких потоках.
    /// </remarks>
    internal sealed class LodSurface
    {
        private const int Corners = 3;

        // Вершины подряд, по три на треугольник.
        private readonly Vector3[] vertices;

        // Сфера вокруг каждого треугольника: дальние треугольники отбрасываются без точного расчёта.
        private readonly Vector3[] centers;

        private readonly float[] radii;

        // Сумма площадей до треугольника включительно: по ней случайная точка чаще попадает на большие треугольники.
        private readonly float[] areas;

        /// <summary>
        /// Читает меши уровня.
        /// </summary>
        /// <param name="renderers">Рендереры уровня.</param>
        public LodSurface(IEnumerable<MeshRenderer> renderers)
        {
            var collected = new List<Vector3>();

            foreach (var renderer in renderers)
            {
                AddMesh(
                    renderer,
                    collected);
            }

            this.vertices = collected.ToArray();

            var count = this.vertices.Length / Corners;

            this.centers = new Vector3[count];
            this.radii = new float[count];
            this.areas = new float[count];

            var area = 0f;

            for (var triangle = 0; triangle < count; triangle++)
            {
                var a = this.vertices[triangle * Corners];
                var b = this.vertices[(triangle * Corners) + 1];
                var c = this.vertices[(triangle * Corners) + 2];

                var center = (a + b + c) / Corners;

                this.centers[triangle] = center;

                this.radii[triangle] =
                    Mathf.Max(
                        (a - center).magnitude,
                        (b - center).magnitude,
                        (c - center).magnitude);

                area +=
                    Vector3.Cross(
                        b - a,
                        c - a).magnitude;

                this.areas[triangle] = area;
            }
        }

        /// <summary>
        /// Нет ни одного треугольника с площадью: сравнивать нечего.
        /// </summary>
        public bool IsEmpty
            => this.areas.Length == 0
            || this.areas[^1] <= 0f;

        private static void AddMesh(
            MeshRenderer renderer,
            List<Vector3> collected)
        {
            var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            var points = mesh.vertices;

            for (var index = 0; index < points.Length; index++)
            {
                points[index] = renderer.transform.TransformPoint(points[index]);
            }

            for (var submesh = 0; submesh < mesh.subMeshCount; submesh++)
            {
                if (mesh.GetTopology(submesh) != MeshTopology.Triangles)
                {
                    continue;
                }

                foreach (var index in mesh.GetTriangles(submesh))
                {
                    collected.Add(points[index]);
                }
            }
        }

        // Ближайшая к точке точка треугольника: вершина, ребро или плоскость (Ericson, Real-Time Collision Detection, 5.1.5).
        private static float GetSqrDistance(
            Vector3 point,
            Vector3 a,
            Vector3 b,
            Vector3 c)
        {
            static float Measure(
                Vector3 from,
                Vector3 to)
            {
                return (from - to).sqrMagnitude;
            }

            var ab = b - a;
            var ac = c - a;

            var toA = point - a;

            var d1 =
                Vector3.Dot(
                    ab,
                    toA);

            var d2 =
                Vector3.Dot(
                    ac,
                    toA);

            if (d1 <= 0f
             && d2 <= 0f)
            {
                return toA.sqrMagnitude;
            }

            var toB = point - b;

            var d3 =
                Vector3.Dot(
                    ab,
                    toB);

            var d4 =
                Vector3.Dot(
                    ac,
                    toB);

            if (d3 >= 0f
             && d4 <= d3)
            {
                return toB.sqrMagnitude;
            }

            var vc = (d1 * d4) - (d3 * d2);

            if (vc <= 0f
             && d1 >= 0f
             && d3 <= 0f
             && d1 - d3 > 0f)
            {
                return Measure(
                    point,
                    a + (ab * (d1 / (d1 - d3))));
            }

            var toC = point - c;

            var d5 =
                Vector3.Dot(
                    ab,
                    toC);

            var d6 =
                Vector3.Dot(
                    ac,
                    toC);

            if (d6 >= 0f
             && d5 <= d6)
            {
                return toC.sqrMagnitude;
            }

            var vb = (d5 * d2) - (d1 * d6);

            if (vb <= 0f
             && d2 >= 0f
             && d6 <= 0f
             && d2 - d6 > 0f)
            {
                return Measure(
                    point,
                    a + (ac * (d2 / (d2 - d6))));
            }

            var va = (d3 * d6) - (d5 * d4);
            var alongB = d4 - d3;
            var alongC = d5 - d6;

            if (va <= 0f
             && alongB >= 0f
             && alongC >= 0f
             && alongB + alongC > 0f)
            {
                return Measure(
                    point,
                    b + ((c - b) * (alongB / (alongB + alongC))));
            }

            var sum = va + vb + vc;

            // У вырожденного треугольника плоскости нет: хватит расстояния до вершины.
            return sum <= 0f
                ? toA.sqrMagnitude
                : Measure(
                    point,
                    a + (ab * (vb / sum)) + (ac * (vc / sum)));
        }

        // Точка поверхности, одинаково вероятная на любом её участке.
        private Vector3 GetRandomPoint(System.Random random)
        {
            var target = (float)random.NextDouble() * this.areas[^1];

            var found =
                Array.BinarySearch(
                    this.areas,
                    target);

            var triangle =
                Mathf.Min(
                    found < 0
                        ? ~found
                        : found,
                    this.areas.Length - 1);

            var root = Mathf.Sqrt((float)random.NextDouble());
            var share = (float)random.NextDouble();

            return
                (this.vertices[triangle * Corners] * (1f - root))
              + (this.vertices[(triangle * Corners) + 1] * (root * (1f - share)))
              + (this.vertices[(triangle * Corners) + 2] * (root * share));
        }

        private float GetDistance(Vector3 point)
        {
            var best = float.MaxValue;
            var bestSqr = float.MaxValue;

            for (var triangle = 0; triangle < this.centers.Length; triangle++)
            {
                var reach = best + this.radii[triangle];

                if ((point - this.centers[triangle]).sqrMagnitude > reach * reach)
                {
                    continue;
                }

                var sqr =
                    GetSqrDistance(
                        point,
                        this.vertices[triangle * Corners],
                        this.vertices[(triangle * Corners) + 1],
                        this.vertices[(triangle * Corners) + 2]);

                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = Mathf.Sqrt(sqr);
                }
            }

            return best;
        }

        /// <summary>
        /// Измеряет, насколько точки этой поверхности отходят от другой.
        /// </summary>
        /// <param name="other">Другая поверхность.</param>
        /// <param name="samples">Сколько точек проверить.</param>
        /// <param name="percentile">Какая доля точек должна уложиться в ответ: отдельные выбросы на экране не видны.</param>
        /// <returns>Отклонение в единицах сцены.</returns>
        public float Measure(
            LodSurface other,
            int samples,
            float percentile)
        {
            // Одинаковые точки при каждом импорте: иначе пороги менялись бы без изменений модели.
            var random = new System.Random(samples);
            var distances = new float[samples];

            for (var index = 0; index < samples; index++)
            {
                distances[index] = other.GetDistance(this.GetRandomPoint(random));
            }

            Array.Sort(distances);

            var last = Mathf.CeilToInt(samples * percentile) - 1;

            return distances[Mathf.Max(
                0,
                last)];
        }
    }
}
