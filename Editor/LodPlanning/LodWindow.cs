using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

using UnityEditor;

using UnityEngine;

using ValidationConstants = PaperFly.RenderKit.Validation.Constants;

namespace PaperFly.RenderKit.LodPlanning
{
    /// <summary>
    /// Окно «LOD локации»: сколько треугольников будет в кадре при разном LOD Bias, до сборки и запуска на телефоне.
    /// </summary>
    internal sealed class LodWindow : EditorWindow
    {
        private LodForecast forecast;

        private LodPreview preview;

        private string problem;

        private string message;

        private string qualityName;

        // Значение в проекте и то, которое примеряют ползунком.
        private float savedBias = 1f;

        private float bias = 1f;

        private float reduction = 10f;

        private LodTotals saved;

        private LodTotals planned;

        private LodTotals limit;

        private IReadOnlyList<LodLoad> loads = Array.Empty<LodLoad>();

        private Vector2 scroll;

        private static string FormatCount(long triangles)
            => triangles >= 1000
                ? $"{(triangles / 1000f).ToString("0.#", CultureInfo.CurrentCulture)} тыс."
                : triangles.ToString(CultureInfo.CurrentCulture);

        private static string FormatChange(
            long before,
            long after)
        {
            if (before == 0)
            {
                return "—";
            }

            var percent = ((float)after / before * 100f) - 100f;

            return Mathf.Abs(percent) < 0.05f
                ? "без изменений"
                : $"{percent.ToString("+0.#;−0.#", CultureInfo.CurrentCulture)} %";
        }

        private static void DrawCells(
            string title,
            GUIStyle style,
            params string[] cells)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(
                    title,
                    style,
                    GUILayout.Width(Constants.TitleWidth));

                foreach (var cell in cells)
                {
                    GUILayout.Label(
                        cell,
                        style,
                        GUILayout.Width(Constants.CellWidth));
                }

                GUILayout.FlexibleSpace();
            }
        }

        [MenuItem(Constants.MenuPath)]
        private static void Open()
            => GetWindow<LodWindow>(Constants.WindowTitle);

        private void OnEnable()
        {
            this.preview = new LodPreview();
            this.Rebuild();
        }

        private void OnDisable()
            => this.preview.Dispose();

        private void OnHierarchyChange()
        {
            this.DropForecast();
            this.Repaint();
        }

        // Прогноз считается по объектам открытой сцены: в другой сцене прежний был бы о чужой локации.
        private void DropForecast()
        {
            this.forecast = null;
            this.preview.Show(null);
            this.problem = "Сцена изменилась. Нажмите «Пересчитать».";
        }

        // Строка «Из окна Scene» идёт за камерой окна.
        private void OnInspectorUpdate()
            => this.Repaint();

        private void Rebuild()
        {
            this.forecast = null;
            this.message = null;
            this.problem = null;
            this.preview.Show(null);
            this.qualityName = AndroidQuality.GetName();
            this.savedBias = AndroidQuality.GetLodBias();
            this.bias = this.savedBias;

            this.forecast = LodForecast.Create();

            if (this.forecast == null)
            {
                this.problem = "В открытой сцене нет моделей. Откройте сцену с локацией.";

                return;
            }

            this.saved = this.forecast.Evaluate(this.savedBias);
            this.limit = this.forecast.Evaluate(Constants.MinBias);
            this.Plan(this.bias);
        }

        private void Plan(float lodBias)
        {
            this.bias = lodBias;
            this.planned = this.forecast.Evaluate(lodBias);
            this.loads = this.forecast.GetLoads(lodBias);
            this.preview.Show(lodBias);
        }

        private void Reduce()
        {
            var target = (long)(this.saved.Average * (1f - (this.reduction / 100f)));

            var isFound =
                this.forecast.TryFindBias(
                    target,
                    out var found);

            this.Plan(found);

            var limitChange =
                FormatChange(
                    this.saved.Average,
                    this.limit.Average);

            this.message = isFound
                ? null
                : $"Столько не убрать: с нынешними моделями предел {limitChange}. Дальше нужны LOD у тяжёлых объектов из списка ниже.";
        }

        private void Apply()
        {
            AndroidQuality.SetLodBias(this.bias);

            this.savedBias = this.bias;
            this.saved = this.planned;

            this.message = $"LOD Bias уровня «{this.qualityName}» записан в Quality Settings этого проекта. На телефон он попадёт с новой сборкой. В других проектах, например в игре, значение своё: поставьте там такое же.";
        }

        private void DrawSettings()
        {
            EditorGUIUtility.labelWidth = Constants.LabelWidth;

            EditorGUI.BeginChangeCheck();

            var next =
                EditorGUILayout.Slider(
                    new GUIContent(
                        "LOD Bias",
                        "Общая поправка для всех объектов: при 0,5 все упрощённые уровни включаются вдвое ближе. Пропорции между объектами сохраняются."),
                    this.bias,
                    Constants.MinBias,
                    Constants.MaxBias);

            if (EditorGUI.EndChangeCheck())
            {
                this.message = null;
                this.Plan(next);
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                this.reduction =
                    EditorGUILayout.Slider(
                        new GUIContent(
                            "Уменьшить на, %",
                            "Насколько меньше треугольников нужно в среднем, чем сейчас. LOD Bias подберётся сам."),
                        this.reduction,
                        0f,
                        90f);

                if (GUILayout.Button(
                        "Подобрать",
                        GUILayout.ExpandWidth(false)))
                {
                    this.Reduce();
                }
            }

            var pixels = ValidationConstants.Lods.PixelTolerance / this.bias;

            EditorGUILayout.LabelField(
                "Резкость при смене LOD",
                $"до {pixels.ToString("0.#", CultureInfo.CurrentCulture)} пикс. на экране телефона");

            EditorGUILayout.LabelField(
                "Окно Scene",
                "рисует LOD с этим значением, пока открыто это окно");

            EditorGUILayout.LabelField(
                "Что посчитано",
                this.forecast.IsLocation
                    ? "модели из пакета локации"
                    : "все модели сцены: пакета локации в ней нет");
        }

        private void DrawRow(
            string title,
            long before,
            long after,
            string lowest)
            => DrawCells(
                title,
                EditorStyles.label,
                FormatCount(before),
                FormatCount(after),
                FormatChange(
                    before,
                    after),
                lowest);

        private void DrawTotals()
        {
            DrawCells(
                "Треугольников в кадре",
                EditorStyles.boldLabel,
                $"Сейчас ({this.savedBias.ToString("0.##", CultureInfo.CurrentCulture)})",
                $"Станет ({this.bias.ToString("0.##", CultureInfo.CurrentCulture)})",
                "Изменение",
                "Предел LOD");

            this.DrawRow(
                "В среднем",
                this.saved.Average,
                this.planned.Average,
                FormatCount(this.limit.Average));

            this.DrawRow(
                "В тяжёлых местах, 5 %",
                this.saved.Heavy,
                this.planned.Heavy,
                FormatCount(this.limit.Heavy));

            var sceneView = SceneView.lastActiveSceneView;

            if (sceneView == null)
            {
                return;
            }

            var transform = sceneView.camera.transform;

            var pose =
                new Pose(
                    transform.position,
                    transform.rotation);

            var before =
                this.forecast.Evaluate(
                    pose,
                    this.savedBias);

            var after =
                this.forecast.Evaluate(
                    pose,
                    this.bias);

            var lowest =
                this.forecast.Evaluate(
                    pose,
                    Constants.MinBias);

            this.DrawRow(
                "Из окна Scene",
                before,
                after,
                FormatCount(lowest));
        }

        private void ShowPeak()
        {
            var sceneView = SceneView.lastActiveSceneView;

            if (sceneView == null)
            {
                return;
            }

            var pose = this.planned.PeakPose;

            sceneView.LookAt(
                pose.position + (pose.forward * sceneView.cameraDistance),
                pose.rotation,
                sceneView.size,
                sceneView.orthographic,
                true);
        }

        private void DrawActions()
        {
            var isSame =
                Mathf.Approximately(
                    this.bias,
                    this.savedBias);

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(isSame))
                {
                    if (GUILayout.Button($"Записать в «{this.qualityName}»"))
                    {
                        this.Apply();
                    }

                    if (GUILayout.Button("Вернуть как сейчас"))
                    {
                        this.message = null;
                        this.Plan(this.savedBias);
                    }
                }

                if (GUILayout.Button("Показать самое тяжёлое место"))
                {
                    this.ShowPeak();
                }

                GUILayout.FlexibleSpace();
            }
        }

        private void DrawLoad(LodLoad load)
        {
            var share = this.planned.Average == 0
                ? 0f
                : (float)load.Average / this.planned.Average * 100f;

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(
                        load.Title,
                        EditorStyles.linkLabel,
                        GUILayout.Width(Constants.TitleWidth)))
                {
                    Selection.objects =
                        load.Targets
                            .Cast<UnityEngine.Object>()
                            .ToArray();

                    EditorGUIUtility.PingObject(load.Targets[0]);
                }

                var cells = new[]
                {
                    load.Targets.Count.ToString(CultureInfo.CurrentCulture),
                    FormatCount(load.Average),
                    $"{share.ToString("0.#", CultureInfo.CurrentCulture)} %",
                    load.HasLod
                        ? "есть"
                        : "нет",
                };

                foreach (var cell in cells)
                {
                    GUILayout.Label(
                        cell,
                        GUILayout.Width(Constants.CellWidth));
                }

                GUILayout.FlexibleSpace();
            }
        }

        private void DrawLoads()
        {
            DrawCells(
                "Самые тяжёлые объекты",
                EditorStyles.boldLabel,
                "Штук",
                "В среднем",
                "Доля",
                "LOD");

            using (var view = new EditorGUILayout.ScrollViewScope(this.scroll))
            {
                this.scroll = view.scrollPosition;

                foreach (var load in this.loads.Take(Constants.ListedObjects))
                {
                    this.DrawLoad(load);
                }
            }
        }

        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button(
                        "Пересчитать",
                        EditorStyles.toolbarButton,
                        GUILayout.ExpandWidth(false)))
                {
                    this.Rebuild();
                    GUIUtility.ExitGUI();
                }

                GUILayout.FlexibleSpace();

                if (this.forecast != null)
                {
                    GUILayout.Label($"LOD Group: {this.forecast.GroupCount} · без LOD: {this.forecast.PlainCount}");
                }
            }
        }

        private void OnGUI()
        {
            // Окно может перерисоваться раньше, чем Unity сообщит о смене сцены.
            if (Event.current.type == EventType.Layout
             && this.forecast is { IsValid: false })
            {
                this.DropForecast();
            }

            this.DrawToolbar();

            if (this.forecast == null)
            {
                EditorGUILayout.HelpBox(
                    this.problem,
                    MessageType.Info);

                return;
            }

            if (this.forecast.IsSingleGroup)
            {
                EditorGUILayout.HelpBox(
                    "На всю локацию одна LOD Group: упрощённые уровни почти никогда не включаются. Отдельные группы Render Kit ставит моделям из пакета локации: проверьте, что модель лежит в нём, и импортируйте её заново (Reimport).",
                    MessageType.Warning);
            }

            this.DrawSettings();
            EditorGUILayout.Space();
            this.DrawTotals();
            EditorGUILayout.Space();
            this.DrawActions();

            if (!string.IsNullOrEmpty(this.message))
            {
                EditorGUILayout.HelpBox(
                    this.message,
                    MessageType.Info);
            }

            EditorGUILayout.Space();
            this.DrawLoads();
        }
    }
}
