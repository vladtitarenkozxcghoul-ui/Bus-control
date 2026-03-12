namespace Avtobusy.Models
{
    public class Tariff
    {
        public int Id { get; set; }

        // Имя / описание тарифа (например "городской", "межгород")
        public string Name { get; set; } = "";

        // Цена за км (в вашей валюте)
        public double PricePerKm { get; set; }

        // Опционально минимальная стоимость
        public double MinPrice { get; set; }

        // Применимый автобусный класс/тип (необязательное поле)
        public string VehicleType { get; set; } = "";

        public override string ToString() => $"{Name} ({PricePerKm:0.##}/km{(MinPrice > 0 ? $", min {MinPrice:0.##}" : "")})";
    }
}
