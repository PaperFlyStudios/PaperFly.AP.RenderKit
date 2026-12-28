using System;
using System.Collections.Generic;
using System.Linq;

using PaperFly.RenderKit.Validation;

using UnityEditor;

using UnityEngine;

namespace PaperFly.RenderKit.LodPlanning
{
    /// <summary>
    /// Прогноз треугольников в кадре при любом LOD Bias, без запуска на телефоне.
    /// </summary>
    /// <remarks>
    /// Что попадает в кадр и какого размера объект на экране, считается один раз на каждое место. LOD Bias
    /// только умножает размер, поэтому пересчёт для нового значения мгновенный. Объекты, закрытые другими, считаются:
    /// их рисует и телефон, если Occlusion Culling не запечён. Тени в реальном времени не учитываются.
    /// </remarks>
    internal sealed class LodForecast
    {
        private const int SearchSteps = 24;

        private readonly List<LodItem> items;

        // Места: камера, номера видимых объектов и их размер на экране при LOD Bias 1.
        private readonly List<(Pose Pose, int[] Items, float[] Heights)> places;

        private LodForecast(
            List<LodItem> items,
            bool isLocation)
        {
            this.items = items;
            this.IsLocation = isLocation;

            this.places =
                LodGrid
                    .Create(items)
                    .Select(this.Look)
                    .ToList();
        }

        /// <summary>
        /// Посчитаны только модели из пакета локации. Иначе пакета в сцене нет, и посчитаны все модели.
        /// </summary>
        public bool IsLocation { get; }

        /// <summary>
        /// Объекты прогноза ещё в сцене. После смены сцены или удаления объекта прогноз нужно собрать заново.
        /// </summary>
        public bool IsValid
            => this.items.All(item => item.Target != null
                                   && (item.Group == null) == !item.HasLod);

        /// <summary>
        /// Все объекты с LOD собраны в одну группу: их поставил импорт Unity, а не Render Kit.
        /// </summary>
        public bool IsSingleGroup
            => this.GroupCount == 1
            && this.items
                .First(item => item.HasLod)
                .Group
                .GetLODs()[0].renderers.Length > 1;

        /// <summary>
        /// Сколько в сцене LOD Group.
        /// </summary>
        public int GroupCount
            => this.items.Count(item => item.HasLod);

        /// <summary>
        /// Сколько в сцене объектов без LOD.
        /// </summary>
        public int PlainCount
            => this.items.Count(item => !item.HasLod);

        private static List<LodItem> CollectItems()
        {
            var groups =
                UnityEngine.Object.FindObjectsByType<LODGroup>(
                    FindObjectsInactive.Exclude,
                    FindObjectsSortMode.None);

            var grouped =
                groups
                    .SelectMany(group => group.GetLODs())
                    .SelectMany(level => level.renderers)
                    .ToHashSet();

            var plain =
                UnityEngine.Object
                    .FindObjectsByType<MeshRenderer>(
                        FindObjectsInactive.Exclude,
                        FindObjectsSortMode.None)
                    .Where(renderer => renderer.enabled
                                    && !grouped.Contains(renderer))
                    .Select(LodItem.Create);

            return groups
                .Select(LodItem.Create)
                .Where(item => item != null)
                .Concat(plain)
                .Where(item => item.FullTriangles > 0)
                .ToList();
        }

        // Модели локации. Самолёты, трасса и прочее из сцены игры в счёт не идут: иначе в игре и в репозитории локации
        // числа были бы разными.
        private static List<LodItem> SelectLocation(IEnumerable<LodItem> items)
        {
            var known = new Dictionary<string, bool>();

            bool IsLocationModel(LodItem item)
            {
                var path = AssetDatabase.GetAssetPath(item.Mesh);

                if (!known.TryGetValue(
                        path,
                        out var isLocation))
                {
                    isLocation =
                        path.Length > 0
                     && (LocationAssets.IsLocationAsset(path)
                      || LocationAssets.IsInstalledLocationAsset(path));

                    known[path] = isLocation;
                }

                return isLocation;
            }

            return items
                .Where(IsLocationModel)
                .ToList();
        }

        private long Count(
            int[] visible,
            float[] heights,
            float lodBias)
        {
            var triangles = 0L;

            for (var index = 0; index < visible.Length; index++)
            {
                triangles += this.items[visible[index]].GetTriangles(heights[index] * lodBias);
            }

            return triangles;
        }

        // Что видно из одного места.
        private (Pose Pose, int[] Items, float[] Heights) Look(Pose pose)
        {
            // Камера Unity смотрит вдоль -Z.
            var toCamera =
                Matrix4x4.Scale(
                    new Vector3(
                        1f,
                        1f,
                        -1f))
              * Matrix4x4.TRS(
                    pose.position,
                    pose.rotation,
                    Vector3.one).inverse;

            var projection =
                Matrix4x4.Perspective(
                    Constants.FieldOfView,
                    Constants.Aspect,
                    Constants.NearClipPlane,
                    Constants.FarClipPlane);

            var planes = GeometryUtility.CalculateFrustumPlanes(projection * toCamera);

            var visible =
                Enumerable
                    .Range(
                        0,
                        this.items.Count)
                    .Where(index => GeometryUtility.TestPlanesAABB(
                        planes,
                        this.items[index].Bounds))
                    .ToArray();

            var heights =
                visible
                    .Select(index => this.items[index].GetHeight(
                        pose.position,
                        Constants.FieldOfView))
                    .ToArray();

            return (pose, visible, heights);
        }

        /// <summary>
        /// Собирает объекты открытой сцены и осматривает её.
        /// </summary>
        /// <returns>Прогноз; <c>null</c>, если в сцене нет моделей.</returns>
        public static LodForecast Create()
        {
            var items = CollectItems();
            var location = SelectLocation(items);

            if (items.Count == 0)
            {
                return null;
            }

            return location.Count > 0
                ? new LodForecast(
                    location,
                    true)
                : new LodForecast(
                    items,
                    false);
        }

        /// <summary>
        /// Треугольники по всем местам.
        /// </summary>
        /// <param name="lodBias">LOD Bias.</param>
        /// <returns>Среднее и тяжёлые места.</returns>
        public LodTotals Evaluate(float lodBias)
        {
            var totals = new long[this.places.Count];

            for (var index = 0; index < totals.Length; index++)
            {
                var (_, visible, heights) = this.places[index];

                totals[index] =
                    this.Count(
                        visible,
                        heights,
                        lodBias);
            }

            var average = totals.Sum() / totals.Length;

            var peak =
                Array.IndexOf(
                    totals,
                    totals.Max());

            Array.Sort(totals);

            var heavyCount = Mathf.CeilToInt(totals.Length * Constants.HeavyShare);

            var heavy = totals
                .Skip(totals.Length - heavyCount)
                .Sum();

            return
                new LodTotals(
                    average,
                    heavy / heavyCount,
                    this.places[peak].Pose);
        }

        /// <summary>
        /// Треугольники из одной точки.
        /// </summary>
        /// <param name="pose">Положение и поворот камеры.</param>
        /// <param name="lodBias">LOD Bias.</param>
        /// <returns>Треугольники в кадре.</returns>
        public long Evaluate(
            Pose pose,
            float lodBias)
        {
            var (_, visible, heights) = this.Look(pose);

            return
                this.Count(
                    visible,
                    heights,
                    lodBias);
        }

        /// <summary>
        /// Подбирает LOD Bias, при котором в среднем не больше заданного числа треугольников.
        /// </summary>
        /// <param name="triangles">Сколько треугольников нужно.</param>
        /// <param name="lodBias">Наибольший подходящий LOD Bias; наименьший возможный, если цель недостижима.</param>
        /// <returns><c>false</c>, если столько не убрать: дальше мешают объекты без LOD.</returns>
        public bool TryFindBias(
            long triangles,
            out float lodBias)
        {
            var low = Constants.MinBias;
            var high = Constants.MaxBias;

            lodBias = low;

            if (this.Evaluate(low).Average > triangles)
            {
                return false;
            }

            for (var step = 0; step < SearchSteps; step++)
            {
                var middle = (low + high) / 2f;

                if (this.Evaluate(middle).Average > triangles)
                {
                    high = middle;
                }
                else
                {
                    low = middle;
                }
            }

            // Вниз до целого шага: треугольников от этого не станет больше.
            var steps = Mathf.Floor(low / Constants.BiasStep);

            lodBias =
                Mathf.Max(
                    steps * Constants.BiasStep,
                    Constants.MinBias);

            return true;
        }

        /// <summary>
        /// Самые тяжёлые объекты.
        /// </summary>
        /// <param name="lodBias">LOD Bias.</param>
        /// <returns>Одинаковые объекты одной строкой, тяжёлые первыми.</returns>
        public IReadOnlyList<LodLoad> GetLoads(float lodBias)
        {
            var totals = new long[this.items.Count];

            foreach (var (_, visible, heights) in this.places)
            {
                for (var index = 0; index < visible.Length; index++)
                {
                    var item = visible[index];

                    totals[item] += this.items[item].GetTriangles(heights[index] * lodBias);
                }
            }

            return this.items
                .Select((item, index) => (Item: item, Triangles: totals[index]))
                .Where(pair => pair.Triangles > 0)
                .GroupBy(pair => (pair.Item.Title, pair.Item.HasLod))
                .Select(
                    group => new LodLoad(
                        group.Key.Title,
                        group
                            .Select(pair => pair.Item.Target)
                            .ToArray(),
                        group.Sum(pair => pair.Triangles) / this.places.Count,
                        group.Key.HasLod))
                .OrderByDescending(load => load.Average)
                .ToArray();
        }
    }
}
