using Microsoft.Data.Sqlite;
using System;

namespace Avtobusy.Models
{
    public class Bus
    {
        public int Id { get; set; }
        public string Number { get; set; } = "";
        public string Model { get; set; } = "";
        public int Capacity { get; set; }
        public double Mileage { get; set; }

        // Новые поля для топливной системы
        public double FuelTankCapacity { get; set; } = 200;
        public double CurrentFuelLevel { get; set; } // НОВОЕ: текущий уровень топлива
        public string FuelType { get; set; } = "Дизель";


        // УДАЛЯЕМ CurrentOdometer - он не нужен

        // Вычисляемые свойства
        public string DisplayInfo => $"{Number} ({Model}) - {CurrentFuelLevel} л";
        public string FullInfo => $"{Number} | {Model} | {Capacity} мест | {CurrentFuelLevel} л";

        public double CurrentOdometer { get; internal set; }

        // НОВЫЙ МЕТОД ДЛЯ ОБНОВЛЕНИЯ ТОПЛИВА
        public static void UpdateBusFuelLevel(int busId, double newFuelLevel)
        {
            const string connectionString = "Data Source=Data/autobusy.db";

            using var conn = new SqliteConnection(connectionString);
            conn.Open();

            using var cmd = new SqliteCommand(
                "UPDATE Buses SET CurrentFuelLevel = @fuelLevel WHERE Id = @busId",
                conn);

            cmd.Parameters.AddWithValue("@fuelLevel", newFuelLevel);
            cmd.Parameters.AddWithValue("@busId", busId);
            cmd.ExecuteNonQuery();
        }

        // МЕТОД ДЛЯ ПОЛУЧЕНИЯ ТЕКУЩЕГО УРОВНЯ ТОПЛИВА ИЗ БАЗЫ
        public static double GetCurrentFuelLevelFromDatabase(int busId)
        {
            const string connectionString = "Data Source=Data/autobusy.db";

            using var conn = new SqliteConnection(connectionString);
            conn.Open();

            using var cmd = new SqliteCommand(
                "SELECT CurrentFuelLevel FROM Buses WHERE Id = @busId", conn);

            cmd.Parameters.AddWithValue("@busId", busId);
            var result = cmd.ExecuteScalar();

            return result != null && result != DBNull.Value ? Convert.ToDouble(result) : 0;
        }
    }
}