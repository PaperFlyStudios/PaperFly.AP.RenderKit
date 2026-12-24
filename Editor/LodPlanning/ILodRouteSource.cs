namespace PaperFly.RenderKit.LodPlanning
{
    /// <summary>
    /// Откуда окно «LOD локации» берёт маршрут камеры.
    /// </summary>
    /// <remarks>
    /// Проект, в котором есть маршруты, реализует интерфейс в своей сборке редактора; окно находит реализацию само. Нужен
    /// конструктор без параметров. Без маршрута окно осматривает локацию по сетке.
    /// </remarks>
    public interface ILodRouteSource
    {
        /// <summary>
        /// Ищет маршрут в открытой сцене.
        /// </summary>
        /// <param name="places">Сколько мест маршрута нужно, с равным шагом.</param>
        /// <returns>Маршрут; <c>null</c>, если его в сцене нет.</returns>
        LodRoute Find(int places);
    }
}
