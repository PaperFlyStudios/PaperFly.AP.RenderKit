namespace PaperFly.RenderKit.LodPlanning
{
    /// <summary>
    /// Настройки окна «LOD локации».
    /// </summary>
    internal static class Constants
    {
        internal const string WindowTitle = "LOD локации";

        internal const string MenuPath = "PaperFly/LOD локации";

        /// <summary>
        /// Камера игры: значения PlayerCamera.prefab. Камера сцены художника не подходит: у неё другой угол и дальность.
        /// </summary>
        internal const float FieldOfView = 64f;

        internal const float NearClipPlane = 0.1f;

        internal const float FarClipPlane = 5000f;

        /// <summary>
        /// Форма экрана телефона, 2340 × 1080: от неё зависит, сколько локации в кадре.
        /// </summary>
        internal const float Aspect = 2340f / 1080f;

        /// <summary>
        /// Локация осматривается по сетке: столько точек по каждой стороне.
        /// </summary>
        internal const int GridSize = 14;

        /// <summary>
        /// Сколько направлений осматривать из каждой точки сетки.
        /// </summary>
        internal const int GridDirections = 12;

        /// <summary>
        /// Доля самых тяжёлых мест, которая усредняется: одно худшее место слишком зависит от того, куда попала точка
        /// сетки.
        /// </summary>
        internal const float HeavyShare = 0.05f;

        /// <summary>
        /// Какую долю объектов с каждого края не считать локацией: иначе сетку растянул бы далёкий фон.
        /// </summary>
        internal const float GridMargin = 0.1f;

        internal const float MinBias = 0.1f;

        internal const float MaxBias = 2f;

        /// <summary>
        /// Шаг подобранного LOD Bias: в настройках удобнее видеть 0,67, а не 0,67226.
        /// </summary>
        internal const float BiasStep = 0.01f;

        /// <summary>
        /// Сколько самых тяжёлых объектов показывать.
        /// </summary>
        internal const int ListedObjects = 30;

        internal const float LabelWidth = 170f;

        internal const float TitleWidth = 230f;

        internal const float CellWidth = 110f;
    }
}
