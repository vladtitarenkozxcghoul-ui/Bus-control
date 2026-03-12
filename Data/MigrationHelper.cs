using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.IO;

namespace Avtobusy.Data
{
    public static class MigrationHelper
    {
        private const string Cs = "Data Source=Data/autobusy.db";

        public static void EnsureSchema()
        {
            System.IO.Directory.CreateDirectory("Data");

            // ПРОСТОЕ РЕШЕНИЕ - УДАЛЯЕМ СТАРУЮ БАЗУ
            if (File.Exists("Data/autobusy.db"))
            {
                File.Delete("Data/autobusy.db");
            }

            using var conn = new SqliteConnection(Cs);
            conn.Open();

            void Execute(string sql)
            {
                using var cmd = new SqliteCommand(sql, conn);
                cmd.ExecuteNonQuery();
            }

            // СОЗДАЕМ ТАБЛИЦЫ С ПРАВИЛЬНОЙ СТРУКТУРОЙ
            Execute(@"CREATE TABLE Buses(
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Number TEXT, 
                Model TEXT, 
                Capacity INTEGER, 
                Mileage REAL,
                FuelTankCapacity REAL, 
                CurrentFuelLevel REAL, 
                FuelType TEXT
            );");

            Execute(@"CREATE TABLE Drivers(
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT, 
                LicenseNumber TEXT, 
                Experience INTEGER,
                Phone TEXT, 
                Category TEXT, 
                MedicalDate TEXT
            );");

            Execute(@"CREATE TABLE RouteRequests(
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                StartPoint TEXT, 
                EndPoint TEXT,
                StartDate TEXT, 
                StartTime TEXT,
                EndDate TEXT, 
                EndTime TEXT,
                BusId INTEGER, 
                DriverId INTEGER,
                Status TEXT, 
                Description TEXT,
                RouteId INTEGER
            );");

            Execute(@"CREATE TABLE MaintenanceRequests(
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                BusId INTEGER, 
                Description TEXT,
                StartDate TEXT, 
                StartTime TEXT,
                EndDate TEXT, 
                EndTime TEXT,
                Date TEXT, 
                Status TEXT,
                Cost REAL, 
                OdometerReading REAL
            );");

            Execute(@"CREATE TABLE Routes(
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT,
                StartPoint TEXT,
                EndPoint TEXT,
                DistanceKm REAL,
                TariffId INTEGER
            );");

            Execute(@"CREATE TABLE RouteStops(
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                RouteId INTEGER,
                Ordinal INTEGER,
                Name TEXT,
                DistanceFromStartKm REAL
            );");

            Execute(@"CREATE TABLE Tariffs(
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT,
                PricePerKm REAL
            );");

            Execute(@"CREATE TABLE FuelRefills(
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                BusId INTEGER NOT NULL,
                RefillDate TEXT NOT NULL,
                Liters REAL NOT NULL,
                PricePerLiter REAL NOT NULL,
                TotalCost REAL NOT NULL,
                RefueledBy TEXT,
                Location TEXT,
                OdometerReading REAL,
                Notes TEXT,
                CreatedAt TEXT DEFAULT CURRENT_TIMESTAMP
            );");

            Execute(@"CREATE TABLE FuelConsumption(
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                BusId INTEGER NOT NULL,
                RouteRequestId INTEGER,
                Date TEXT NOT NULL,
                LitersUsed REAL NOT NULL,
                DistanceKm REAL NOT NULL,
                ConsumptionPer100Km REAL NOT NULL,
                CreatedAt TEXT DEFAULT CURRENT_TIMESTAMP
            );");

            Execute(@"CREATE TABLE Waybills(
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                WaybillNumber TEXT UNIQUE,
                RouteRequestId INTEGER NOT NULL,
                IssueDate TEXT NOT NULL,
                DriverId INTEGER NOT NULL,
                BusId INTEGER NOT NULL,
                StartOdometer REAL,
                EndOdometer REAL,
                TotalDistance REAL,
                FuelConsumed REAL,
                PassengersCount INTEGER,
                Status TEXT DEFAULT 'Создан',
                DispatcherSignature TEXT,
                DriverSignature TEXT,
                CreatedAt TEXT DEFAULT CURRENT_TIMESTAMP
            );");

            Execute(@"CREATE TABLE WaybillRoutes(
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                WaybillId INTEGER NOT NULL,
                RouteId INTEGER NOT NULL,
                StartTime TEXT,
                EndTime TEXT,
                PassengersCount INTEGER,
                Notes TEXT
            );");

            Execute(@"CREATE TABLE DriverShifts(
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                DriverId INTEGER NOT NULL,
                StartDate TEXT,
                StartTime TEXT,
                EndDate TEXT,
                EndTime TEXT,
                Notes TEXT,
                CreatedAt TEXT DEFAULT CURRENT_TIMESTAMP
            );");

            Execute(@"CREATE TABLE MedicalChecks(
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                DriverId INTEGER NOT NULL,
                CheckDate TEXT NOT NULL,
                NextCheckDate TEXT,
                Result TEXT,
                Notes TEXT,
                CreatedAt TEXT DEFAULT CURRENT_TIMESTAMP
            );");

            // ДОБАВЛЯЕМ ТЕСТОВЫЕ ДАННЫЕ
            SeedTestData(conn);
        }

        public static void SeedTestData(SqliteConnection conn = null)
        {
            bool shouldCloseConnection = false;

            try
            {
                if (conn == null)
                {
                    conn = new SqliteConnection(Cs);
                    conn.Open();
                    shouldCloseConnection = true;
                }

                void Execute(string sql)
                {
                    using var cmd = new SqliteCommand(sql, conn);
                    cmd.ExecuteNonQuery();
                }

                // ТЕСТОВЫЕ АВТОБУСЫ - ТЕПЕРЬ С CurrentFuelLevel
                Execute(@"
                    INSERT INTO Buses (Number, Model, Capacity, Mileage, FuelTankCapacity, CurrentFuelLevel, FuelType) 
                    VALUES 
                    ('А123BC', 'ЛИАЗ-5256', 50, 120000, 200, 80, 'Дизель'),
                    ('В456DE', 'ПАЗ-3205', 25, 85000, 150, 120, 'Дизель'),
                    ('С789FG', 'МАЗ-206', 45, 95000, 180, 45, 'Дизель')
                ");

                // ТЕСТОВЫЕ ВОДИТЕЛИ
                Execute(@"
                    INSERT INTO Drivers (Name, LicenseNumber, Experience, Phone, Category, MedicalDate) 
                    VALUES 
                    ('Иван Иванов', 'AB123456', 5, '+79001234567', 'D', '2024-12-31'),
                    ('Петр Петров', 'CD789012', 3, '+79007654321', 'D', '2024-11-30'),
                    ('Сергей Сергеев', 'EF345678', 7, '+79009876543', 'D', '2024-10-31')
                ");

                // ТЕСТОВЫЕ МАРШРУТЫ
                Execute(@"
                    INSERT INTO Routes (Name, StartPoint, EndPoint, DistanceKm, TariffId) 
                    VALUES 
                    ('Маршрут 1', 'Центр', 'Станция', 15.5, 1),
                    ('Маршрут 2', 'Вокзал', 'Аэропорт', 25.3, 1),
                    ('Маршрут 3', 'Север', 'Юг', 18.7, 1)
                ");

                // ТЕСТОВЫЕ ТАРИФЫ
                Execute(@"
                    INSERT INTO Tariffs (Name, PricePerKm) 
                    VALUES 
                    (1, 'Стандартный', 25.50),
                    (2, 'Льготный', 15.00),
                    (3, 'Экспресс', 35.00)
                ");

                // ТЕСТОВЫЕ ОСТАНОВКИ
                Execute(@"
                    INSERT INTO RouteStops (RouteId, Ordinal, Name, DistanceFromStartKm) 
                    VALUES 
                    (1, 1, 'Центр', 0.0),
                    (1, 2, 'Площадь', 3.5),
                    (1, 3, 'Станция', 15.5),
                    (2, 1, 'Вокзал', 0.0),
                    (2, 2, 'Шоссе', 12.0),
                    (2, 3, 'Аэропорт', 25.3)
                ");

                // ТЕСТОВЫЕ ЗАПРАВКИ
                Execute(@"
                    INSERT INTO FuelRefills (BusId, RefillDate, Liters, PricePerLiter, TotalCost, RefueledBy, Location, OdometerReading) 
                    VALUES 
                    (1, '2024-01-15', 100.0, 55.50, 5550.0, 'Иванов И.И.', 'АЗС №1', 125000),
                    (2, '2024-01-16', 80.0, 56.00, 4480.0, 'Петров П.П.', 'АЗС №2', 98000)
                ");

                // ТЕСТОВЫЕ ЗАЯВКИ НА РЕЙСЫ
                Execute(@"
                    INSERT INTO RouteRequests (StartPoint, EndPoint, StartDate, StartTime, EndDate, EndTime, BusId, DriverId, Status, Description, RouteId) 
                    VALUES 
                    ('Остановка А','Остановка Б','2025-11-10','12:12','2025-11-10','12:33',1,1,'Запланирован','Тестовый рейс', 1),
                    ('Остановка C','Остановка D','2025-11-11','09:00','2025-11-11','11:00',2,2,'Запланирован','Утренний рейс', 2)
                ");

                // ТЕСТОВЫЕ ПУТЕВЫЕ ЛИСТЫ
                Execute(@"
                    INSERT INTO Waybills (WaybillNumber, RouteRequestId, IssueDate, DriverId, BusId, StartOdometer, EndOdometer, TotalDistance, FuelConsumed, PassengersCount, Status) 
                    VALUES 
                    ('АБ-20240115-001', 1, '2024-01-15', 1, 1, 124800, 125000, 200, 95.5, 45, 'Завершен')
                ");

                Console.WriteLine("Тестовые данные успешно добавлены");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка добавления тестовых данных: {ex.Message}");
            }
            finally
            {
                if (shouldCloseConnection && conn != null)
                {
                    conn.Close();
                    conn.Dispose();
                }
            }
        }

        private static void EnsureColumns(SqliteConnection conn, string table, Dictionary<string, string> cols)
        {
            var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var cmd = new SqliteCommand($"PRAGMA table_info('{table}')", conn))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    if (!r.IsDBNull(1)) existing.Add(r.GetString(1));
                }
            }

            foreach (var c in cols)
            {
                if (!existing.Contains(c.Key))
                {
                    try
                    {
                        using var cmd = new SqliteCommand($"ALTER TABLE {table} ADD COLUMN {c.Key} {c.Value};", conn);
                        cmd.ExecuteNonQuery();
                    }
                    catch
                    {
                        // ignore
                    }
                }
            }
        }
    }
}