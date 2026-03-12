namespace Avtobusy.Models
{
    using System.Collections.Generic;
    using System.Linq;

    public class Route
    {
        public int Id { get; set; }

        // Короткое название/код маршрута
        public string Name { get; set; } = "";

        // Стартовая и финишная точки (для быстрого показа)
        public string StartPoint { get; set; } = "";
        public string EndPoint { get; set; } = "";

        // Общая длина маршрута (км)
        public double DistanceKm { get; set; }

        // Опционально: расчетный тариф (ссылкой)
        public int? TariffId { get; set; }

        // Human-friendly
        public string Display => string.IsNullOrWhiteSpace(Name) ? $"{StartPoint} → {EndPoint}" : $"{Name} ({StartPoint} → {EndPoint})";

        // Остановка можно загружать отдельной таблицей RouteStops (см. MigrationHelper)
        // Для UI удобство: список остановок (не хранится в БД в этой модели, заполняется при чтении)
        public List<RouteStop>? Stops { get; set; }

        // Получить нормализованный маршрут (строка)
        public string StopsDisplay => Stops == null || Stops.Count == 0 ? Display : string.Join(" → ", Stops.Select(s => s.Name));
    }

    public class RouteStop
    {
        public int Id { get; set; }
        public int RouteId { get; set; }
        public int Ordinal { get; set; } // порядок остановки
        public string Name { get; set; } = "";
        public double? DistanceFromStartKm { get; set; } // расстояние от начала маршрута
    }
}
