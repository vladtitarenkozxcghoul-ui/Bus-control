using System;

namespace Avtobusy.Models
{
    public class Waybill
    {
        public int Id { get; set; }
        public string WaybillNumber { get; set; } = "";
        public int RouteRequestId { get; set; }
        public string IssueDate { get; set; } = "";
        public int DriverId { get; set; }
        public int BusId { get; set; }
        public double StartOdometer { get; set; }
        public double EndOdometer { get; set; }
        public double TotalDistance => Math.Round(EndOdometer - StartOdometer, 1);
        public double FuelConsumed { get; set; }
        public int PassengersCount { get; set; }
        public double CurrentOdometer { get; set; }
        public string Status { get; set; } = "Создан";
        public string DispatcherSignature { get; set; } = "";
        public string DriverSignature { get; set; } = "";
        public string CreatedAt { get; set; } = "";

        // Navigation properties
        public RouteRequest? RouteRequest { get; set; }
        public Driver? Driver { get; set; }
        public Bus? Bus { get; set; }

        // Display properties
        public string DriverName => Driver?.Name ?? "";
        public string BusNumber => Bus?.Number ?? "";
        public string RouteInfo => RouteRequest?.GetRouteDisplay() ?? "";

        // Дополнительное свойство для внешнего доступа
        public string DisplayRouteInfo { get; set; } = "";

        // НОВЫЕ СВОЙСТВА ДЛЯ ОСТАНОВОК И ТАРИФА
        public string RouteStopsInfo { get; set; } = "";
        public string TariffInfo { get; set; } = "";
    }

    public class WaybillRoute
    {
        public int Id { get; set; }
        public int WaybillId { get; set; }
        public int RouteId { get; set; }
        public string StartTime { get; set; } = "";
        public string EndTime { get; set; } = "";
        public int PassengersCount { get; set; }
        public string Notes { get; set; } = "";

        // Navigation properties
        public Route? Route { get; set; }
        public string RouteName => Route?.Display ?? "";
    }

    public class WaybillTemplate
    {
        public RouteRequest RouteRequest { get; set; } = new();
        public double StartOdometer { get; set; }
        public double FuelLevel { get; set; }
        public string AdditionalNotes { get; set; } = "";
    }
}