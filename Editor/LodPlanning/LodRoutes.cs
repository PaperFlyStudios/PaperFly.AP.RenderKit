using System;
using System.Collections.Generic;
using System.Linq;

using UnityEditor;

using UnityEngine;

namespace PaperFly.RenderKit.LodPlanning
{
    /// <summary>
    /// Выбирает места для осмотра: маршрут проекта или сетку по локации.
    /// </summary>
    internal static class LodRoutes
    {
        private static LodRoute FindProjectRoute()
            => TypeCache
                .GetTypesDerivedFrom<ILodRouteSource>()
                .Where(type => !type.IsAbstract)
                .Select(type => (ILodRouteSource)Activator.CreateInstance(type))
                .Select(source => source.Find(Constants.Places))
                .FirstOrDefault(route => route != null
                                      && route.Places.Count > 0);

        // Границы, в которых стоит большинство объектов по одной оси.
        private static (float Min, float Max) GetRange(IEnumerable<float> positions)
        {
            var sorted =
                positions
                    .OrderBy(position => position)
                    .ToArray();

            var margin = Mathf.FloorToInt(sorted.Length * Constants.GridMargin);

            return (sorted[margin], sorted[sorted.Length - 1 - margin]);
        }

        private static LodRoute CreateGrid(IReadOnlyList<LodItem> items)
        {
            var centers =
                items
                    .Select(item => item.Bounds.center)
                    .ToArray();

            var (left, right) = GetRange(centers.Select(center => center.x));
            var (bottom, top) = GetRange(centers.Select(center => center.y));
            var (back, front) = GetRange(centers.Select(center => center.z));

            var places = new List<Pose>();

            for (var index = 0; index < Constants.GridSize * Constants.GridSize; index++)
            {
                var column = index % Constants.GridSize;
                var row = index / Constants.GridSize;

                // Точки в серединах клеток: на самом краю половина направлений смотрела бы в пустоту.
                var position =
                    new Vector3(
                        Mathf.Lerp(
                            left,
                            right,
                            (column + 0.5f) / Constants.GridSize),
                        (bottom + top) / 2f,
                        Mathf.Lerp(
                            back,
                            front,
                            (row + 0.5f) / Constants.GridSize));

                for (var direction = 0; direction < Constants.GridDirections; direction++)
                {
                    var angle = 360f * direction / Constants.GridDirections;

                    places.Add(
                        new Pose(
                            position,
                            Quaternion.AngleAxis(
                                angle,
                                Vector3.up)));
                }
            }

            return
                new LodRoute(
                    "сетка по локации",
                    places,
                    null);
        }

        /// <summary>
        /// Выбирает места.
        /// </summary>
        /// <param name="items">Объекты сцены, хотя бы один.</param>
        /// <returns>Маршрут проекта, а без него — сетка по локации.</returns>
        public static LodRoute Find(IReadOnlyList<LodItem> items)
            => FindProjectRoute() ?? CreateGrid(items);
    }
}
