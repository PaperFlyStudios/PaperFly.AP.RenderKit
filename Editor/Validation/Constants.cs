namespace PaperFly.RenderKit.Validation
{
    /// <summary>
    /// Пути, пороги и имена, общие для валидации локаций.
    /// </summary>
    internal static class Constants
    {
        /// <summary>
        /// Заголовок окна отчёта.
        /// </summary>
        internal const string WindowTitle = "Валидация локаций";

        /// <summary>
        /// Версия обработчика импорта. Увеличение переимпортирует все модели и текстуры проекта.
        /// </summary>
        internal const uint PostprocessorVersion = 3;

        /// <summary>
        /// Пути к пресетам и признак файлов локации.
        /// </summary>
        internal static class Paths
        {
            /// <summary>
            /// Пресет импорта FBX локации.
            /// </summary>
            internal const string ModelPreset = "Packages/com.paperfly.renderkit/Presets/LocationModel.preset";

            /// <summary>
            /// Пресет импорта текстур локации.
            /// </summary>
            internal const string TexturePreset = "Packages/com.paperfly.renderkit/Presets/LocationTexture.preset";

            /// <summary>
            /// Фрагмент пути, по которому файл подключённого пакета считается частью локации (старый признак).
            /// </summary>
            internal const string LocationMarker = "/Locations/";
        }

        /// <summary>
        /// Пункты меню.
        /// </summary>
        internal static class Menu
        {
            /// <summary>
            /// Открывает окно отчёта.
            /// </summary>
            internal const string Report = "PaperFly/Валидация/Отчёт";

            /// <summary>
            /// Проверяет все локации проекта заново.
            /// </summary>
            internal const string ValidateLocations = "PaperFly/Валидация/Проверить локации";

            /// <summary>
            /// Открывает окно привязки материалов моделей.
            /// </summary>
            internal const string Materials = "PaperFly/Валидация/Материалы моделей";
        }

        /// <summary>
        /// Расчёт порогов LOD Group.
        /// </summary>
        internal static class Lods
        {
            /// <summary>
            /// Наибольшее отличие упрощённого уровня от LOD0 на экране, пикселей, при LOD Bias 1.
            /// </summary>
            internal const float PixelTolerance = 2f;

            /// <summary>
            /// Высота кадра телефона в игре: 1080 строк с масштабом рендеринга 0.8.
            /// </summary>
            internal const float ScreenHeight = 864f;

            /// <summary>
            /// Сколько точек поверхности сравнивать.
            /// </summary>
            internal const int Samples = 300;

            /// <summary>
            /// Доля точек, по которой берётся отличие: отдельные выбросы на экране не видны.
            /// </summary>
            internal const float Percentile = 0.95f;

            /// <summary>
            /// Наименьшая разница соседних порогов: каждый следующий не больше этой доли предыдущего.
            /// </summary>
            internal const float HeightStep = 0.99f;
        }

        /// <summary>
        /// Пороги сравнения трансформов.
        /// </summary>
        internal static class Tolerances
        {
            /// <summary>
            /// Отклонение масштаба от 1, которое считается точной единицей.
            /// </summary>
            internal const float ExactScale = 1e-6f;

            /// <summary>
            /// Отклонение масштаба от 1, до которого оно считается шумом экспорта (0.9999 вместо 1).
            /// </summary>
            internal const float NoisyScale = 1e-3f;

            /// <summary>
            /// Относительная точность сравнения с масштабом артефакта экспорта.
            /// </summary>
            internal const float ExportArtifactScale = 1e-3f;
        }

        /// <summary>
        /// Шаблоны имён.
        /// </summary>
        internal static class Names
        {
            /// <summary>
            /// Имена объектов, которые Blender даёт по умолчанию.
            /// </summary>
            internal const string BlenderDefaultObjectPattern =
                @"^(Cube|Plane|Circle|Cylinder|Cone|Sphere|Icosphere|Torus|Grid|Suzanne|Monkey|Empty|Camera|Light|Point|Sun|Spot|Area|Text|Mesh|Object|BezierCurve|BezierCircle|NurbsPath|Armature)(\.\d{3})?$";

            /// <summary>
            /// Имена материалов, которые Blender даёт по умолчанию.
            /// </summary>
            internal const string BlenderDefaultMaterialPattern = @"^Material(\.\d{3})?$";

            /// <summary>
            /// Имена, которые Blender даёт атрибутам и их материалам: Attribute, Attribute.007, Attribute.ClipFace.
            /// </summary>
            internal const string BlenderDefaultAttributePattern = @"^Attribute(\..+)?$";

            /// <summary>
            /// Уровень LOD в конце имени: Tree_LOD0, Tree_LOD1.
            /// </summary>
            internal const string LodPattern = @"^(?<base>.+)_LOD(?<level>\d+)$";

            /// <summary>
            /// Последний код символа ASCII.
            /// </summary>
            internal const int MaxAsciiCode = 127;
        }

        /// <summary>
        /// Масштабы, которые экспортёр Blender записывает вложенным мешам при Apply Transform.
        /// </summary>
        internal static class ExportArtifact
        {
            /// <summary>
            /// Масштаб при переводе сантиметров в метры.
            /// </summary>
            internal const float SmallScale = 0.01f;

            /// <summary>
            /// Обратный масштаб.
            /// </summary>
            internal const float LargeScale = 100f;
        }

        /// <summary>
        /// Пределы размеров моделей и текстур.
        /// </summary>
        internal static class Limits
        {
            /// <summary>
            /// Предел координат по каждой оси. Дальше точности float не хватает, и на лайтмапах появляются полосы.
            /// </summary>
            internal const float MaxCoordinate = 2048f;

            /// <summary>
            /// Сколько самых дальних объектов перечислять в отчёте поимённо.
            /// </summary>
            internal const int MaxReportedOutliers = 20;

            /// <summary>
            /// Материалов на одном меше, больше которых — предупреждение. Каждый материал — отдельный вызов отрисовки.
            /// </summary>
            internal const int MaxMaterialsPerRenderer = 4;

            /// <summary>
            /// Вершин в одном меше, больше которых нужен 32-битный индекс.
            /// </summary>
            internal const int MaxVerticesPerMesh = 65535;

            /// <summary>
            /// Платформы, чьи переопределения максимального размера текстуры учитываются.
            /// </summary>
            internal static readonly string[] TexturePlatforms = { "Android", "iPhone" };
        }
    }
}
