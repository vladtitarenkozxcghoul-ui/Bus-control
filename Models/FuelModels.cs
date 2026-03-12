using System;

namespace Avtobusy.Models
{
    public class FuelRefill
    {
        public int Id { get; set; }
        public int BusId { get; set; }
        public string RefillDate { get; set; } = "";
        public double Liters { get; set; }
        public double PricePerLiter { get; set; }
        public double TotalCost => Math.Round(Liters * PricePerLiter, 2);
        public string RefueledBy { get; set; } = "";
        public string Location { get; set; } = "";
        public double OdometerReading { get; set; }
        public string Notes { get; set; } = "";
        public string CreatedAt { get; set; } = "";

        // Navigation properties
        public Bus? Bus { get; set; }
        public string BusNumber => Bus?.Number ?? "";
    }

    public class FuelConsumption
    {
        public int Id { get; set; }
        public int BusId { get; set; }
        public int? RouteRequestId { get; set; }
        public string Date { get; set; } = "";
        public double LitersUsed { get; set; }
        public double DistanceKm { get; set; }
        public double ConsumptionPer100Km => DistanceKm > 0 ? Math.Round((LitersUsed / DistanceKm) * 100, 2) : 0;
        public string CreatedAt { get; set; } = "";

        // Navigation properties
        public Bus? Bus { get; set; }
        public RouteRequest? RouteRequest { get; set; }
    }

    public class BusFuelInfo
    {
        public int BusId { get; set; }
        public string BusNumber { get; set; } = "";
        public double Mileage { get; set; } // ИЗМЕНИЛИ с CurrentOdometer на Mileage
        public double FuelTankCapacity { get; set; }
        public double CurrentFuelLevel { get; set; } // ИЗМЕНИЛИ
        public double LastKnownFuelLevel { get; set; }
        public DateTime LastRefillDate { get; set; }
        public double AverageConsumption { get; set; }
        public double EstimatedRange => AverageConsumption > 0 ? Math.Round(CurrentFuelLevel / AverageConsumption * 100, 1) : 0;
    }
}
