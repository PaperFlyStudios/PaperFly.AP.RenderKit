using System.Linq;
using System.Threading.Tasks;

using UnityEngine;

namespace PaperFly.RenderKit.Validation.Lods
{
    /// <summary>
    /// Ставит каждому объекту модели свою LOD Group и считает, с какого размера на экране включать упрощённые уровни.
    /// </summary>
    /// <remarks>
    /// <para>Unity ставит на весь FBX одну LOD Group, на корень. Она сравнивает с экраном размер всей локации, поэтому
    /// упрощённые уровни не включаются почти никогда.</para>
    /// <para>Порог считается по модели: уровень включается, когда его отличие от LOD0 на экране телефона становится не
    /// больше <see cref="Constants.Lods.PixelTolerance"/>. Общая поправка сразу для всех объектов — LOD Bias в
    /// Quality Settings: при 0.5 все уровни включаются вдвое ближе.</para>
    /// </remarks>
    internal static class LodGroupBuilder
    {
        // Отличие каждого упрощённого уровня от LOD0, в единицах сцены.
        private static float[] MeasureDeviations(LodSurface[] surfaces)
        {
            var detailed = surfaces[0];
            var deviations = new float[surfaces.Length - 1];

            for (var index = 0; index < deviations.Length; index++)
            {
                var simplified = surfaces[index + 1];

                if (detailed.IsEmpty
                 || simplified.IsEmpty)
                {
                    continue;
                }

                // В обе стороны: в одну видно лишнее, в другую — пропавшие части.
                deviations[index] =
                    Mathf.Max(
                        detailed.Measure(
                            simplified,
                            Constants.Lods.Samples,
                            Constants.Lods.Percentile),
                        simplified.Measure(
                            detailed,
                            Constants.Lods.Samples,
                            Constants.Lods.Percentile));
            }

            return deviations;
        }

        // Размер на экране, с которого включается следующий уровень. Последний уровень рисуется на любом расстоянии.
        private static float[] GetHeights(
            float size,
            float[] deviations)
        {
            var heights = new float[deviations.Length + 1];
            var previous = 1f;

            for (var index = 0; index < deviations.Length; index++)
            {
                var pixels = deviations[index] * Constants.Lods.ScreenHeight;

                var height = pixels > 0f
                    ? Constants.Lods.PixelTolerance * size / pixels
                    : previous;

                // Unity требует, чтобы пороги убывали.
                previous =
                    Mathf.Min(
                        height,
                        previous * Constants.Lods.HeightStep);

                heights[index] = previous;
            }

            return heights;
        }

        private static float GetScale(Transform transform)
        {
            var scale = transform.lossyScale;

            return
                Mathf.Max(
                    Mathf.Abs(scale.x),
                    Mathf.Abs(scale.y),
                    Mathf.Abs(scale.z));
        }

        private static LOD[] CreateLevels(
            LodSet set,
            float[] heights)
            => set.Levels
                .Select(
                    (renderers, index) => new LOD(
                        heights[index],
                        renderers))
                .ToArray();

        private static void AddGroup(
            LodSet set,
            float[] deviations)
        {
            var group = set.Owner.AddComponent<LODGroup>();

            // Размер группы Unity считает по рендерерам, поэтому сначала уровни ставятся с временными порогами.
            group.SetLODs(
                CreateLevels(
                    set,
                    GetHeights(
                        1f,
                        new float[deviations.Length])));

            group.RecalculateBounds();

            var size = group.size * GetScale(group.transform);

            group.SetLODs(
                CreateLevels(
                    set,
                    GetHeights(
                        size,
                        deviations)));
        }

        /// <summary>
        /// Заменяет общую LOD Group модели отдельными.
        /// </summary>
        /// <param name="root">Корень импортированной модели.</param>
        public static void Rebuild(GameObject root)
        {
            var sets = LodSet.FindAll(root);

            if (sets.Count == 0)
            {
                return;
            }

            foreach (var group in root.GetComponentsInChildren<LODGroup>(true))
            {
                Object.DestroyImmediate(group);
            }

            var surfaces =
                sets
                    .Select(set => set.Levels
                        .Select(level => new LodSurface(level))
                        .ToArray())
                    .ToArray();

            var deviations = new float[sets.Count][];

            Parallel.For(
                0,
                sets.Count,
                index => deviations[index] = MeasureDeviations(surfaces[index]));

            for (var index = 0; index < sets.Count; index++)
            {
                AddGroup(
                    sets[index],
                    deviations[index]);
            }
        }
    }
}
