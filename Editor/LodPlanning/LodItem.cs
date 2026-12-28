using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

using UnityEngine;

namespace PaperFly.RenderKit.LodPlanning
{
    /// <summary>
    /// Объект локации в прогнозе треугольников: LOD Group со всеми уровнями или рендерер без LOD.
    /// </summary>
    internal sealed class LodItem
    {
        private const string LodMark = "_LOD";

        private const char IndexSeparator = '.';

        // Пороги уровней; у объекта без LOD пусто.
        private readonly float[] heights;

        // Треугольники уровней; у объекта без LOD одно число.
        private readonly long[] triangles;

        private LodItem(
            GameObject target,
            string title,
            IReadOnlyList<Renderer> detailed,
            float[] heights,
            long[] triangles)
        {
            this.Target = target;
            this.Title = title;
            this.heights = heights;
            this.triangles = triangles;

            var bounds = detailed[0].bounds;

            foreach (var renderer in detailed.Skip(1))
            {
                bounds.Encapsulate(renderer.bounds);
            }

            this.Bounds = bounds;

            this.Mesh = detailed[0].TryGetComponent<MeshFilter>(out var filter)
                ? filter.sharedMesh
                : null;
        }

        /// <summary>
        /// Объект сцены.
        /// </summary>
        public GameObject Target { get; }

        /// <summary>
        /// Имя модели без номера экземпляра и уровня LOD: одинаковые объекты в списке складываются.
        /// </summary>
        public string Title { get; }

        /// <summary>
        /// Габариты в сцене.
        /// </summary>
        public Bounds Bounds { get; }

        /// <summary>
        /// Меш самого подробного уровня: по его файлу видно, из локации ли объект.
        /// </summary>
        public Mesh Mesh { get; }

        /// <summary>
        /// LOD Group объекта; <c>null</c>, если LOD нет.
        /// </summary>
        public LODGroup Group { get; private set; }

        /// <summary>
        /// Есть ли у объекта LOD.
        /// </summary>
        public bool HasLod
            => this.heights.Length > 0;

        /// <summary>
        /// Треугольники самого подробного уровня.
        /// </summary>
        public long FullTriangles
            => this.triangles[0];

        private static long CountTriangles(Renderer renderer)
        {
            if (!renderer.TryGetComponent<MeshFilter>(out var filter)
             || filter.sharedMesh == null)
            {
                return 0;
            }

            var mesh = filter.sharedMesh;
            var indices = 0L;

            for (var submesh = 0; submesh < mesh.subMeshCount; submesh++)
            {
                indices += mesh.GetIndexCount(submesh);
            }

            return indices / 3;
        }

        private static string GetTitle(string name)
        {
            var lod =
                name.LastIndexOf(
                    LodMark,
                    StringComparison.Ordinal);

            var title = lod > 0
                ? name.Substring(
                    0,
                    lod)
                : name;

            var separator = title.LastIndexOf(IndexSeparator);

            var isIndexed =
                separator > 0
             && int.TryParse(
                    title.Substring(separator + 1),
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out _);

            return isIndexed
                ? title.Substring(
                    0,
                    separator)
                : title;
        }

        /// <summary>
        /// Создаёт объект по LOD Group.
        /// </summary>
        /// <param name="group">LOD Group.</param>
        /// <returns>Объект; <c>null</c>, если в LOD0 нет рендереров.</returns>
        public static LodItem Create(LODGroup group)
        {
            var levels =
                group
                    .GetLODs()
                    .Select(level => level.renderers
                        .Where(renderer => renderer != null)
                        .ToArray())
                    .ToArray();

            if (levels.Length == 0
             || levels[0].Length == 0)
            {
                return null;
            }

            var heights =
                group
                    .GetLODs()
                    .Select(level => level.screenRelativeTransitionHeight)
                    .ToArray();

            var triangles =
                levels
                    .Select(level => level.Sum(CountTriangles))
                    .ToArray();

            return new LodItem(
                group.gameObject,
                GetTitle(levels[0][0].name),
                levels[0],
                heights,
                triangles)
            {
                Group = group,
            };
        }

        /// <summary>
        /// Создаёт объект по рендереру без LOD.
        /// </summary>
        /// <param name="renderer">Рендерер.</param>
        /// <returns>Объект.</returns>
        public static LodItem Create(Renderer renderer)
            => new LodItem(
                renderer.gameObject,
                GetTitle(renderer.name),
                new[] { renderer },
                Array.Empty<float>(),
                new[] { CountTriangles(renderer) });

        /// <summary>
        /// Какую долю высоты экрана занимает объект при LOD Bias 1. Так же размер считает Unity, выбирая уровень.
        /// </summary>
        /// <param name="position">Положение камеры.</param>
        /// <param name="fieldOfView">Угол обзора по вертикали, градусы.</param>
        /// <returns>Доля высоты; у объекта без LOD она ни на что не влияет.</returns>
        public float GetHeight(
            Vector3 position,
            float fieldOfView)
        {
            if (!this.HasLod)
            {
                return 1f;
            }

            var transform = this.Group.transform;
            var scale = transform.lossyScale;

            var largest =
                Mathf.Max(
                    Mathf.Abs(scale.x),
                    Mathf.Abs(scale.y),
                    Mathf.Abs(scale.z));

            var distance =
                Vector3.Distance(
                    transform.TransformPoint(this.Group.localReferencePoint),
                    position);

            var visibleHeight =
                2f
              * distance
              * Mathf.Tan(Mathf.Deg2Rad * fieldOfView / 2f);

            return visibleHeight <= 0f
                ? float.MaxValue
                : this.Group.size * largest / visibleHeight;
        }

        /// <summary>
        /// Сколько треугольников рисуется.
        /// </summary>
        /// <param name="height">Доля высоты экрана, которую занимает объект, с учётом LOD Bias.</param>
        /// <returns>Треугольники выбранного уровня; 0, если объект слишком мал и не рисуется.</returns>
        public long GetTriangles(float height)
        {
            if (this.heights.Length == 0)
            {
                return this.triangles[0];
            }

            for (var level = 0; level < this.heights.Length; level++)
            {
                if (height >= this.heights[level])
                {
                    return this.triangles[level];
                }
            }

            return 0;
        }
    }
}
