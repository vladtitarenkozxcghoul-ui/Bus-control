namespace Avtobusy.Models
{
    public class Driver
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string LicenseNumber { get; set; } = "";
        public int Experience { get; set; }
        public string Phone { get; set; } = "";
        public string Category { get; set; } = "";
        public string MedicalDate { get; set; } = "";

        // Вычисляемые свойства
        public string DisplayInfo => $"{Name} ({LicenseNumber})";
        public bool IsMedicalValid
        {
            get
            {
                if (DateTime.TryParse(MedicalDate, out var medicalDate))
                {
                    return medicalDate >= DateTime.Now.Date;
                }
                return false;
            }
        }
    }
}
