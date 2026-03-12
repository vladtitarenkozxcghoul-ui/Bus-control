namespace Avtobusy.Models
{
    public class RouteRequest
    {
        public int Id { get; set; }

        // Поля для прямого ввода (оставляем для обратной совместимости)
        public string StartPoint { get; set; } = "";
        public string EndPoint { get; set; } = "";

        // Ссылка на маршрут (новое поле)
        public int? RouteId { get; set; }

        // даты/время хранятся в БД как строки (yyyy-MM-dd) и (HH:mm)
        public string StartDate { get; set; } = "";
        public string StartTime { get; set; } = "";
        public string EndDate { get; set; } = "";
        public string EndTime { get; set; } = "";

        public int? BusId { get; set; }
        public int? DriverId { get; set; }

        public string Status { get; set; } = "";

        // Вспомогательные для UI
        public string BusDisplay { get; set; } = "";
        public string DriverDisplay { get; set; } = "";
        public string RouteDisplay { get; set; } = ""; // Добавляем для отображения маршрута

        public string StartFull => string.IsNullOrWhiteSpace(StartDate) && string.IsNullOrWhiteSpace(StartTime) ? "" :
                                   string.IsNullOrWhiteSpace(StartTime) ? StartDate : $"{StartDate} {StartTime}";

        public string EndFull => string.IsNullOrWhiteSpace(EndDate) && string.IsNullOrWhiteSpace(EndTime) ? "" :
                                 string.IsNullOrWhiteSpace(EndTime) ? EndDate : $"{EndDate} {EndTime}";

        // Обновляем RouteDisplay для работы с маршрутами
        public string GetRouteDisplay()
        {
            if (RouteId.HasValue && !string.IsNullOrWhiteSpace(RouteDisplay))
                return RouteDisplay;

            return string.IsNullOrWhiteSpace(StartPoint) && string.IsNullOrWhiteSpace(EndPoint) ?
                   "-" : $"{StartPoint} → {EndPoint}";
        }
    }
}