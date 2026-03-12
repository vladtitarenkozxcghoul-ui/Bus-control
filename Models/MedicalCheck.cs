// File: Models/MedicalCheck.cs
// Автор: assistant
namespace Avtobusy.Models
{
    public class MedicalCheck
    {
        public int Id { get; set; }
        public int DriverId { get; set; }
        public string Date { get; set; } = "";
        public string Result { get; set; } = "";
        public string Notes { get; set; } = "";
    }
}
