// File: Models/DriverShift.cs
// Автор: assistant
namespace Avtobusy.Models
{
    public class DriverShift
    {
        public int Id { get; set; }
        public int DriverId { get; set; }
        public string StartDate { get; set; } = ""; // yyyy-MM-dd
        public string StartTime { get; set; } = ""; // HH:mm
        public string EndDate { get; set; } = "";
        public string EndTime { get; set; } = "";
        public string Notes { get; set; } = "";
        public string CreatedAt { get; set; } = "";
    }
}
