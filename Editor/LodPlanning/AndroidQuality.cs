using System;
using System.Linq;

using UnityEditor;

using UnityEngine;

namespace PaperFly.RenderKit.LodPlanning
{
    /// <summary>
    /// LOD Bias уровня качества, с которым проект запускается на Android.
    /// </summary>
    /// <remarks>
    /// В редакторе может быть выбран другой уровень, поэтому значение читается и пишется в самих Quality Settings.
    /// </remarks>
    internal static class AndroidQuality
    {
        private const string Platform = "Android";

        private static SerializedProperty FindLevel(SerializedObject settings)
        {
            var levels = settings.FindProperty("m_QualitySettings");
            var defaults = settings.FindProperty("m_PerPlatformDefaultQuality");

            var index =
                Enumerable
                    .Range(
                        0,
                        defaults.arraySize)
                    .Select(defaults.GetArrayElementAtIndex)
                    .Where(entry => string.Equals(
                        entry.FindPropertyRelative("first").stringValue,
                        Platform,
                        StringComparison.Ordinal))
                    .Select(entry => entry.FindPropertyRelative("second").intValue)
                    .FirstOrDefault();

            return
                levels.GetArrayElementAtIndex(
                    Mathf.Clamp(
                        index,
                        0,
                        levels.arraySize - 1));
        }

        private static SerializedObject Open()
            => new SerializedObject(QualitySettings.GetQualitySettings());

        /// <summary>
        /// Имя уровня качества.
        /// </summary>
        /// <returns>Например «Mobile».</returns>
        public static string GetName()
        {
            using (var settings = Open())
            {
                return FindLevel(settings).FindPropertyRelative("name").stringValue;
            }
        }

        /// <summary>
        /// Читает LOD Bias.
        /// </summary>
        /// <returns>Значение из Quality Settings.</returns>
        public static float GetLodBias()
        {
            using (var settings = Open())
            {
                return FindLevel(settings).FindPropertyRelative("lodBias").floatValue;
            }
        }

        /// <summary>
        /// Записывает LOD Bias в Quality Settings.
        /// </summary>
        /// <param name="lodBias">Новое значение.</param>
        public static void SetLodBias(float lodBias)
        {
            using (var settings = Open())
            {
                FindLevel(settings).FindPropertyRelative("lodBias").floatValue = lodBias;
                settings.ApplyModifiedProperties();
            }

            AssetDatabase.SaveAssets();
        }
    }
}
