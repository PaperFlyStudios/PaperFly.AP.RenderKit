using System.Collections.Generic;

using UnityEngine;

namespace PaperFly.RenderKit.LodPlanning
{
    /// <summary>
    /// Вклад одинаковых объектов в треугольники кадра.
    /// </summary>
    internal sealed class LodLoad
    {
        /// <summary>
        /// Создаёт строку списка.
        /// </summary>
        /// <param name="title">Имя модели.</param>
        /// <param name="targets">Объекты сцены.</param>
        /// <param name="average">Треугольники в среднем по всем местам.</param>
        /// <param name="hasLod">Есть ли LOD.</param>
        public LodLoad(
            string title,
            IReadOnlyList<GameObject> targets,
            long average,
            bool hasLod)
        {
            this.Title = title;
            this.Targets = targets;
            this.Average = average;
            this.HasLod = hasLod;
        }

        /// <summary>
        /// Имя модели.
        /// </summary>
        public string Title { get; }

        /// <summary>
        /// Объекты сцены.
        /// </summary>
        public IReadOnlyList<GameObject> Targets { get; }

        /// <summary>
        /// Треугольники в среднем по всем местам.
        /// </summary>
        public long Average { get; }

        /// <summary>
        /// Есть ли LOD.
        /// </summary>
        public bool HasLod { get; }
    }
}
