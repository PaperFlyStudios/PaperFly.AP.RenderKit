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
        /// <param name="peak">В самом тяжёлом месте.</param>
        /// <param name="peakPose">Камера в самом тяжёлом месте.</param>
        public LodTotals(
            long average,
            long peak,
            UnityEngine.Pose peakPose)
        {
            this.Average = average;
            this.Peak = peak;
            this.PeakPose = peakPose;
        }

        /// <summary>
        /// В среднем по всем местам.
        /// </summary>
        public long Average { get; }

        /// <summary>
        /// В самом тяжёлом месте.
        /// </summary>
        public long Peak { get; }

        /// <summary>
        /// Камера в самом тяжёлом месте.
        /// </summary>
        public UnityEngine.Pose PeakPose { get; }
    }
}
