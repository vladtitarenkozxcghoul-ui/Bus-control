// File: Models/DriverSchedule.cs
// Автор: assistant
namespace Avtobusy.Models
{
    public class DriverSchedule
    {
        public int Id { get; set; }
        public int DriverId { get; set; }
        public int DayOfWeek { get; set; } // 0..6
        public string StartTime { get; set; } = "";
        public string EndTime { get; set; } = "";
        public string Description { get; set; } = "";
    }
}
