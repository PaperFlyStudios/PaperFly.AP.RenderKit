namespace PaperFly.RenderKit.LodPlanning
{
    /// <summary>
    /// Треугольники в кадре по всем местам при одном значении LOD Bias.
    /// </summary>
    internal readonly struct LodTotals
    {
        /// <summary>
        /// Создаёт итог.
        /// </summary>
        /// <param name="average">В среднем по всем местам.</param>
        /// <param name="heavy">В тяжёлых местах.</param>
        /// <param name="peakPose">Камера в самом тяжёлом месте.</param>
        public LodTotals(
            long average,
            long heavy,
            UnityEngine.Pose peakPose)
        {
            this.Average = average;
            this.Heavy = heavy;
            this.PeakPose = peakPose;
        }

        /// <summary>
        /// В среднем по всем местам.
        /// </summary>
        public long Average { get; }

        /// <summary>
        /// В тяжёлых местах: среднее по доле <see cref="Constants.HeavyShare"/> самых тяжёлых.
        /// </summary>
        public long Heavy { get; }

        /// <summary>
        /// Камера в самом тяжёлом месте.
        /// </summary>
        public UnityEngine.Pose PeakPose { get; }
    }
}
