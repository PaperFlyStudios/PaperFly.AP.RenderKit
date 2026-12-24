using System.IO;

using PaperFly.RenderKit.Acceptance;
using PaperFly.RenderKit.Validation;

namespace PaperFly.RenderKit
{
    /// <summary>
    /// Определяет, чей это проект: художников (локация), игры или стенда замеров. От этого зависят хуки и пункты меню.
    /// </summary>
    /// <remarks>
    /// <para>Проект локации: в Assets лежит пакет локации исходниками — папка с package.json, помеченным
    /// ключевым словом paperfly-location, или с манифестом выпуска.</para>
    /// <para>Стенд замеров: в проекте есть файл ProjectSettings/PaperFly/RenderBench. Пакеты локаций в нём
    /// подключены, как в игре, но только для замеров: приёма и его хука нет, версии переключаются окном версий.</para>
    /// <para>Проект игры: через Packages/manifest.json подключён пакет локации (с тем же ключевым словом,
    /// манифестом выпуска или папкой Locations), и это не стенд.</para>
    /// <para>Если не подходит ни то ни другое, например при работе над самим Render Kit, доступно всё.</para>
    /// Результат запоминается до перезагрузки скриптов: смена пакетов всё равно её вызывает.
    /// </remarks>
    internal static class ProjectRole
    {
        /// <summary>
        /// Файл-признак стенда замеров, путь от корня проекта.
        /// </summary>
        public const string BenchMarkerPath = "ProjectSettings/PaperFly/RenderBench";

        private static bool? isLocationProject;

        private static bool? isBenchProject;

        private static bool? isGameProject;

        /// <summary>
        /// Проект художников: в Assets есть пакет локации.
        /// </summary>
        public static bool IsLocationProject
            => isLocationProject ??= LocationAssets.FindSourcePackageFiles().Count > 0;

        /// <summary>
        /// Стенд замеров рендеринга: есть файл-признак стенда.
        /// </summary>
        public static bool IsBenchProject
            => isBenchProject ??= File.Exists(BenchMarkerPath);

        /// <summary>
        /// Проект игры: подключён пакет локации, и это не стенд.
        /// </summary>
        public static bool IsGameProject
            => isGameProject ??= !IsBenchProject && InstalledLocation.FindAll().Count > 0;

        /// <summary>
        /// Нужны ли инструменты художника: проверка, материалы, подготовка выпуска.
        /// </summary>
        public static bool HasLocationTools
            => IsLocationProject
            || (!IsGameProject && !IsBenchProject);

        /// <summary>
        /// Нужен ли приём локаций.
        /// </summary>
        public static bool HasGameTools
            => IsGameProject
            || (!IsLocationProject && !IsBenchProject);

        /// <summary>
        /// Нужно ли окно версий локаций: в игре и на стенде.
        /// </summary>
        public static bool HasVersionTools
            => HasGameTools
            || IsBenchProject;
    }
}
