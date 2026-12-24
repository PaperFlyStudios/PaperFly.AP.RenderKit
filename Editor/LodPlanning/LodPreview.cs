using System;

using UnityEditor;

using UnityEngine;
using UnityEngine.Rendering;

namespace PaperFly.RenderKit.LodPlanning
{
    /// <summary>
    /// Рисует окно Scene с примеряемым LOD Bias.
    /// </summary>
    /// <remarks>
    /// Значение подменяется только на время отрисовки камеры окна Scene и сразу возвращается: Quality Settings и окно Game
    /// остаются с прежним.
    /// </remarks>
    internal sealed class LodPreview : IDisposable
    {
        // Значение проекта, пока рисуется окно Scene.
        private float? original;

        private float? bias;

        /// <summary>
        /// Начинает следить за отрисовкой камер.
        /// </summary>
        public LodPreview()
        {
            RenderPipelineManager.beginCameraRendering += this.OnBeginCamera;
            RenderPipelineManager.endCameraRendering += this.OnEndCamera;
        }

        private void Restore()
        {
            if (this.original.HasValue)
            {
                QualitySettings.lodBias = this.original.Value;
                this.original = null;
            }
        }

        private void OnBeginCamera(
            ScriptableRenderContext context,
            Camera camera)
        {
            // Если прошлая камера упала с ошибкой, её конец не пришёл и значение ещё подменено.
            this.Restore();

            if (!this.bias.HasValue
             || camera.cameraType != CameraType.SceneView)
            {
                return;
            }

            this.original = QualitySettings.lodBias;
            QualitySettings.lodBias = this.bias.Value;
        }

        private void OnEndCamera(
            ScriptableRenderContext context,
            Camera camera)
            => this.Restore();

        /// <summary>
        /// Показывает окно Scene с этим LOD Bias.
        /// </summary>
        /// <param name="lodBias">LOD Bias; <c>null</c> — как в Quality Settings.</param>
        public void Show(float? lodBias)
        {
            if (this.bias != lodBias)
            {
                this.bias = lodBias;
                SceneView.RepaintAll();
            }
        }

        /// <summary>
        /// Возвращает окну Scene LOD Bias проекта.
        /// </summary>
        public void Dispose()
        {
            RenderPipelineManager.beginCameraRendering -= this.OnBeginCamera;
            RenderPipelineManager.endCameraRendering -= this.OnEndCamera;

            this.Restore();
            this.Show(null);
        }
    }
}
