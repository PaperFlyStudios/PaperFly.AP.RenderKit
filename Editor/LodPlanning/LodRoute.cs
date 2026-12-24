using System.Collections.Generic;

using UnityEngine;

namespace PaperFly.RenderKit.LodPlanning
{
    /// <summary>
    /// Места, из которых окно «LOD локации» осматривает локацию.
    /// </summary>
    public sealed class LodRoute
    {
        /// <summary>
        /// Создаёт список мест.
        /// </summary>
        /// <param name="title">Название для окна.</param>
        /// <param name="places">Положения и повороты камеры.</param>
        /// <param name="camera">Камера, угол и дальность которой брать; <c>null</c> — как у камеры игры.</param>
        public LodRoute(
            string title,
            IReadOnlyList<Pose> places,
            Camera camera)
        {
            this.Title = title;
            this.Places = places;

            this.FieldOfView = camera == null
                ? Constants.FieldOfView
                : camera.fieldOfView;

            this.Near = camera == null
                ? Constants.NearClipPlane
                : camera.nearClipPlane;

            this.Far = camera == null
                ? Constants.FarClipPlane
                : camera.farClipPlane;
        }

        /// <summary>
        /// Название для окна.
        /// </summary>
        public string Title { get; }

        /// <summary>
        /// Положения и повороты камеры.
        /// </summary>
        public IReadOnlyList<Pose> Places { get; }

        /// <summary>
        /// Угол обзора по вертикали, градусы.
        /// </summary>
        public float FieldOfView { get; }

        /// <summary>
        /// Ближняя плоскость отсечения.
        /// </summary>
        public float Near { get; }

        /// <summary>
        /// Дальняя плоскость отсечения.
        /// </summary>
        public float Far { get; }
    }
}
