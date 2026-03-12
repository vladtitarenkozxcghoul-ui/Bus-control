namespace Avtobusy.Models
{
    public class MaintenanceRequest
    {
        public int Id { get; set; }
        public int BusId { get; set; }
        public string Description { get; set; } = "";
        public string Status { get; set; } = "";
        public string StartDate { get; set; } = "";
        public string StartTime { get; set; } = "";
        public string EndDate { get; set; } = "";
        public string EndTime { get; set; } = "";
    }
}
