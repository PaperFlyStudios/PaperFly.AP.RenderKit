using System.Collections.Generic;
using System.Linq;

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

        private readonly LodRoute route;

        // Места: камера и видимые объекты с их размером на экране при LOD Bias 1.
        private readonly List<(Pose Pose, (LodItem Item, float Height)[] Visible)> places;

        private LodForecast(
            List<LodItem> items,
            LodRoute route)
        {
            this.items = items;
            this.route = route;

            this.places =
                route.Places
                    .Select(pose => (pose, this.FindVisible(pose)))
                    .ToList();
        }

        /// <summary>
        /// Откуда осматривается локация.
        /// </summary>
        public string RouteTitle
            => this.route.Title;

        /// <summary>
        /// Сколько мест осмотрено.
        /// </summary>
        public int PlaceCount
            => this.places.Count;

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
                Object.FindObjectsByType<LODGroup>(
                    FindObjectsInactive.Exclude,
                    FindObjectsSortMode.None);

            var grouped =
                groups
                    .SelectMany(group => group.GetLODs())
                    .SelectMany(level => level.renderers)
                    .ToHashSet();

            var plain =
                Object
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

        private static long Count(
            (LodItem Item, float Height)[] visible,
            float lodBias)
            => visible.Sum(entry => entry.Item.GetTriangles(entry.Height * lodBias));

        private (LodItem Item, float Height)[] FindVisible(Pose pose)
        {
            float GetHeight(LodItem item)
            {
                return
                    item.GetHeight(
                        pose.position,
                        this.route.FieldOfView);
            }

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
                    this.route.FieldOfView,
                    Constants.Aspect,
                    this.route.Near,
                    this.route.Far);

            var planes = GeometryUtility.CalculateFrustumPlanes(projection * toCamera);

            return this.items
                .Where(item => GeometryUtility.TestPlanesAABB(
                    planes,
                    item.Bounds))
                .Select(item => (item, GetHeight(item)))
                .ToArray();
        }

        /// <summary>
        /// Собирает объекты открытой сцены и осматривает её.
        /// </summary>
        /// <returns>Прогноз; <c>null</c>, если в сцене нет моделей.</returns>
        public static LodForecast Create()
        {
            var items = CollectItems();

            return items.Count == 0
                ? null
                : new LodForecast(
                    items,
                    LodRoutes.Find(items));
        }

        /// <summary>
        /// Треугольники по всем местам.
        /// </summary>
        /// <param name="lodBias">LOD Bias.</param>
        /// <returns>Среднее и самое тяжёлое место.</returns>
        public LodTotals Evaluate(float lodBias)
        {
            var sum = 0L;
            var peak = -1L;
            var peakPose = Pose.identity;

            foreach (var (pose, visible) in this.places)
            {
                var triangles =
                    Count(
                        visible,
                        lodBias);

                sum += triangles;

                if (triangles > peak)
                {
                    peak = triangles;
                    peakPose = pose;
                }
            }

            return
                new LodTotals(
                    sum / this.places.Count,
                    peak,
                    peakPose);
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
            => Count(
                this.FindVisible(pose),
                lodBias);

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
            var totals = new Dictionary<LodItem, long>();

            foreach (var (_, visible) in this.places)
            {
                foreach (var (item, height) in visible)
                {
                    totals.TryGetValue(
                        item,
                        out var total);

                    totals[item] = total + item.GetTriangles(height * lodBias);
                }
            }

            return totals
                .GroupBy(pair => (pair.Key.Title, HasLod: pair.Key.HasLod))
                .Select(
                    group => new LodLoad(
                        group.Key.Title,
                        group
                            .Select(pair => pair.Key.Target)
                            .ToArray(),
                        group.Sum(pair => pair.Value) / this.places.Count,
                        group.Key.HasLod))
                .OrderByDescending(load => load.Average)
                .ToArray();
        }
    }
}
