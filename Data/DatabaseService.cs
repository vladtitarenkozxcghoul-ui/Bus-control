// File: Data/DatabaseService.cs
using Microsoft.Data.Sqlite;
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Avtobusy.Data
{
    public static class DatabaseService
    {
        private const string connectionString = "Data Source=Data/autobusy.db";

        public static void Initialize()
        {
            Directory.CreateDirectory("Data");

            // Создаем соединение
            using var conn = new SqliteConnection(connectionString);
            conn.Open();

            // Проверяем и добавляем недостающие столбцы
            CheckAndAddMissingColumns(conn);

            // Функция для выполнения SQL команд с обработкой ошибок
            void Execute(string sql)
            {
                try
                {
                    using var cmd = new SqliteCommand(sql, conn);
                    cmd.ExecuteNonQuery();
                }
                catch (SqliteException ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Ошибка создания таблицы: {ex.Message}");
                }
            }

            // Core tables
            string[] tables =
            {
                // Таблица пользователей (НОВАЯ - ДОБАВЛЕНА)
                @"CREATE TABLE IF NOT EXISTS Users(
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Username TEXT UNIQUE NOT NULL,
                    PasswordHash TEXT NOT NULL,
                    Role TEXT NOT NULL DEFAULT 'Pending',
                    FullName TEXT NOT NULL,
                    Email TEXT,
                    Phone TEXT,
                    IsActive BOOLEAN DEFAULT 1,
                    CreatedAt TEXT DEFAULT CURRENT_TIMESTAMP,
                    LastLogin TEXT
                );",

                // Основные таблицы
                @"CREATE TABLE IF NOT EXISTS Buses(
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Number TEXT,
                    Model TEXT,
                    Capacity INTEGER,
                    Mileage REAL,
                    FuelTankCapacity REAL,
                    CurrentFuelLevel REAL,
                    FuelType TEXT DEFAULT 'Дизель',
CurrentOdometer REAL DEFAULT 0
                );",

                @"CREATE TABLE IF NOT EXISTS Drivers(
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT,
                    LicenseNumber TEXT,
                    Experience INTEGER,
                    Phone TEXT,
                    MedicalDate TEXT,
                    Category TEXT,
                    UserId INTEGER, -- Ссылка на пользователя
                    FOREIGN KEY(UserId) REFERENCES Users(Id)
                );",

                @"CREATE TABLE RouteRequests(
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
);",
@"CREATE TABLE IF NOT EXISTS MaintenanceRequests(
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    BusId INTEGER,
    Description TEXT,
    Status TEXT,
    StartDate TEXT,
    StartTime TEXT,
    EndDate TEXT,
    EndTime TEXT,
    Cost REAL,
    OdometerReading REAL
);",

                // Маршруты, тарифы, остановки
                @"CREATE TABLE IF NOT EXISTS Routes(
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT,
                    StartPoint TEXT,
                    EndPoint TEXT,
                    DistanceKm REAL,
                    TariffId INTEGER,
                    CreatedBy INTEGER,
                    FOREIGN KEY(CreatedBy) REFERENCES Users(Id)
                );",

                @"CREATE TABLE IF NOT EXISTS RouteStops(
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    RouteId INTEGER,
                    Ordinal INTEGER,
                    Name TEXT,
                    DistanceFromStartKm REAL
                );",

                @"CREATE TABLE IF NOT EXISTS Tariffs(
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT,
                    PricePerKm REAL
                );",

                // Смены и расписания водителей
                @"CREATE TABLE IF NOT EXISTS DriverShifts(
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    DriverId INTEGER NOT NULL,
                    StartDate TEXT,
                    StartTime TEXT,
                    EndDate TEXT,
                    EndTime TEXT,
                    Notes TEXT,
                    CreatedAt TEXT
                );",

                @"CREATE TABLE IF NOT EXISTS DriverSchedules(
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    DriverId INTEGER NOT NULL,
                    DayOfWeek INTEGER NOT NULL,
                    StartTime TEXT,
                    EndTime TEXT,
                    Description TEXT
                );",

                // ИСПРАВЛЕНО: Changed CheckDate to Date to match demo data
                @"CREATE TABLE IF NOT EXISTS MedicalChecks(
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    DriverId INTEGER NOT NULL,
                    Date TEXT NOT NULL,
                    Result TEXT
                );",

                // Топливо и путевые листы
                @"CREATE TABLE IF NOT EXISTS FuelRefills(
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
                    CreatedAt TEXT DEFAULT CURRENT_TIMESTAMP,
                    CreatedBy INTEGER,
                    FOREIGN KEY(CreatedBy) REFERENCES Users(Id)
                );",

                @"CREATE TABLE IF NOT EXISTS Waybills(
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    WaybillNumber TEXT UNIQUE,
                    RouteRequestId INTEGER NOT NULL,
                    IssueDate TEXT NOT NULL,
                    DriverId INTEGER NOT NULL,
                    BusId INTEGER NOT NULL,
                    StartOdometer REAL,
                    EndOdometer REAL,
                    TotalDistance REAL,
CurrentOdometer REAL,
                    FuelConsumed REAL,
                    PassengersCount INTEGER,
                    Status TEXT DEFAULT 'Создан',
                    DispatcherSignature TEXT,
                    DriverSignature TEXT,
                    CreatedAt TEXT DEFAULT CURRENT_TIMESTAMP,
                    CreatedBy INTEGER,
                    ApprovedBy INTEGER,
                    FOREIGN KEY(CreatedBy) REFERENCES Users(Id),
                    FOREIGN KEY(ApprovedBy) REFERENCES Users(Id)
                );",

                // Таблица действий пользователей (логирование)
                @"CREATE TABLE IF NOT EXISTS UserActivities(
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    UserId INTEGER NOT NULL,
                    Action TEXT NOT NULL,
                    Details TEXT,
                    Timestamp TEXT DEFAULT CURRENT_TIMESTAMP,
                    FOREIGN KEY(UserId) REFERENCES Users(Id)
                );"
            };

            // Создаем все таблицы
            foreach (var sql in tables)
            {
                Execute(sql);
            }

            // Проверяем и добавляем демо-данные
            SeedDemoData(conn);
        }

        private static void CheckAndAddMissingColumns(SqliteConnection conn)
        {
            try
            {
                // Проверяем и добавляем столбец CreatedBy в таблице RouteRequests
                if (!ColumnExists(conn, "RouteRequests", "CreatedBy"))
                {
                    using var cmd = new SqliteCommand(
                        "ALTER TABLE RouteRequests ADD COLUMN CreatedBy INTEGER", conn);
                    cmd.ExecuteNonQuery();
                    System.Diagnostics.Debug.WriteLine("Добавлен столбец CreatedBy в RouteRequests");
                }

                // Проверяем и добавляем столбец CreatedBy в таблице MaintenanceRequests
                if (!ColumnExists(conn, "MaintenanceRequests", "CreatedBy"))
                {
                    using var cmd = new SqliteCommand(
                        "ALTER TABLE MaintenanceRequests ADD COLUMN CreatedBy INTEGER", conn);
                    cmd.ExecuteNonQuery();
                    System.Diagnostics.Debug.WriteLine("Добавлен столбец CreatedBy в MaintenanceRequests");
                }

                // Проверяем и добавляем столбец CreatedBy в таблице Routes
                if (!ColumnExists(conn, "Routes", "CreatedBy"))
                {
                    using var cmd = new SqliteCommand(
                        "ALTER TABLE Routes ADD COLUMN CreatedBy INTEGER", conn);
                    cmd.ExecuteNonQuery();
                    System.Diagnostics.Debug.WriteLine("Добавлен столбец CreatedBy в Routes");
                }

                // Проверяем и добавляем столбец CreatedBy в таблице FuelRefills
                if (!ColumnExists(conn, "FuelRefills", "CreatedBy"))
                {
                    using var cmd = new SqliteCommand(
                        "ALTER TABLE FuelRefills ADD COLUMN CreatedBy INTEGER", conn);
                    cmd.ExecuteNonQuery();
                    System.Diagnostics.Debug.WriteLine("Добавлен столбец CreatedBy в FuelRefills");
                }

                // Проверяем и добавляем столбец CreatedBy в таблице Waybills
                if (!ColumnExists(conn, "Waybills", "CreatedBy"))
                {
                    using var cmd = new SqliteCommand(
                        "ALTER TABLE Waybills ADD COLUMN CreatedBy INTEGER", conn);
                    cmd.ExecuteNonQuery();
                    System.Diagnostics.Debug.WriteLine("Добавлен столбец CreatedBy в Waybills");
                }


                // Проверяем и добавляем столбец ApprovedBy в таблице Waybills
                if (!ColumnExists(conn, "Waybills", "ApprovedBy"))
                {
                    using var cmd = new SqliteCommand(
                        "ALTER TABLE Waybills ADD COLUMN ApprovedBy INTEGER", conn);
                    cmd.ExecuteNonQuery();
                    System.Diagnostics.Debug.WriteLine("Добавлен столбец ApprovedBy в Waybills");
                }

                if (!ColumnExists(conn, "Users", "LastLogin"))
                {
                    using var cmd = new SqliteCommand(
                        "ALTER TABLE Users ADD COLUMN LastLogin TEXT", conn);
                    cmd.ExecuteNonQuery();
                    System.Diagnostics.Debug.WriteLine("Добавлен столбец LastLogin в Users");
                }
                if (!ColumnExists(conn, "MaintenanceRequests", "Date"))
                {
                    using var cmd = new SqliteCommand(
                        "ALTER TABLE MaintenanceRequests ADD COLUMN Date TEXT", conn);
                    cmd.ExecuteNonQuery();
                    System.Diagnostics.Debug.WriteLine("Добавлен столбец Date в MaintenanceRequests");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка при проверке столбцов: {ex.Message}");
            }
        }

        private static bool ColumnExists(SqliteConnection conn, string tableName, string columnName)
        {
            try
            {
                // Сначала проверяем, существует ли таблица
                using var checkTable = new SqliteCommand(
                    $"SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='{tableName}'",
                    conn);
                var tableExists = Convert.ToInt64(checkTable.ExecuteScalar()) > 0;

                if (!tableExists)
                    return false;

                // Теперь проверяем существование столбца
                using var cmd = new SqliteCommand(
                    $"SELECT COUNT(*) FROM pragma_table_info('{tableName}') WHERE name='{columnName}'",
                    conn);

                var result = cmd.ExecuteScalar();
                return Convert.ToInt64(result) > 0;
            }
            catch
            {
                // Если таблица не существует, возвращаем false
                return false;
            }
        }

        private static void SeedDemoData(SqliteConnection conn)
        {
            try
            {
                string HashPassword(string password)
                {
                    using var md5 = MD5.Create();
                    var bytes = Encoding.UTF8.GetBytes(password);
                    var hash = md5.ComputeHash(bytes);
                    return BitConverter.ToString(hash).Replace("-", "").ToLower();
                }

                // 1. Проверяем и добавляем пользователей
                using (var cmd = new SqliteCommand("SELECT COUNT(*) FROM Users", conn))
                {
                    var count = (long)cmd.ExecuteScalar();
                    if (count == 0)
                    {
                        using var ins = conn.CreateCommand();
                        ins.CommandText = @"
                    INSERT INTO Users (Username, PasswordHash, Role, FullName, Email, Phone, IsActive, LastLogin) VALUES
                    ('admin', @adminHash, 'Admin', 'Главный администратор', 'admin@avtobusy.ru', '+79991234567', 1, '2025-01-01 08:30:00'),
                    ('dispatcher', @dispHash, 'Dispatcher', 'Диспетчер Иванова', 'dispatcher@avtobusy.ru', '+79992345678', 1, '2025-01-01 09:15:00'),
                    ('driver1', @driver1Hash, 'Driver', 'Водитель Петров И.С.', 'driver1@avtobusy.ru', '+79993456789', 1, '2025-01-01 10:00:00'),
                    ('driver2', @driver2Hash, 'Driver', 'Водитель Сидоров А.В.', 'driver2@avtobusy.ru', '+79994567890', 1, '2025-01-01 11:30:00'),
                    ('mechanic', @mechHash, 'Mechanic', 'Механик Кузнецов П.М.', 'mechanic@avtobusy.ru', '+79995678901', 1, '2025-01-01 14:00:00'),
                    ('newuser', @newHash, 'Pending', 'Новый пользователь', 'new@example.com', '+79996789012', 1, NULL)";

                        ins.Parameters.AddWithValue("@adminHash", HashPassword("admin123"));
                        ins.Parameters.AddWithValue("@dispHash", HashPassword("disp123"));
                        ins.Parameters.AddWithValue("@driver1Hash", HashPassword("driver123"));
                        ins.Parameters.AddWithValue("@driver2Hash", HashPassword("driver123"));
                        ins.Parameters.AddWithValue("@mechHash", HashPassword("mech123"));
                        ins.Parameters.AddWithValue("@newHash", HashPassword("newuser123"));

                        ins.ExecuteNonQuery();
                    }
                }

                // 2. Проверяем и добавляем демо-данные для автобусов
                using (var cmdB = new SqliteCommand("SELECT COUNT(*) FROM Buses", conn))
                {
                    var cb = (long)cmdB.ExecuteScalar();
                    if (cb == 0)
                    {
                        using var ins = conn.CreateCommand();
                        ins.CommandText = @"
INSERT INTO Buses(Number, Model, Capacity, Mileage, FuelTankCapacity, CurrentFuelLevel, FuelType, CurrentOdometer) VALUES
('A123BC', 'ЛИАЗ-5256', 45, 120000.5, 200, 150, 'Дизель', 125000),
('B456DE', 'ПАЗ-3205', 30, 98000.0, 150, 120, 'Дизель', 98000),
('C789FG', 'Volkswagen Crafter', 20, 50000.0, 120, 80, 'Дизель', 50000),
('X321YZ', 'МАЗ-206', 40, 145000.0, 200, 50, 'Дизель', 145000)";
                        ins.ExecuteNonQuery();

                    }
                }

                // 3. Проверяем и добавляем демо-данные для водителей
                using (var cmdD = new SqliteCommand("SELECT COUNT(*) FROM Drivers", conn))
                {
                    var cd = (long)cmdD.ExecuteScalar();
                    if (cd == 0)
                    {
                        // Получаем ID пользователей-водителей
                        int driver1Id = 0, driver2Id = 0;

                        // ИСПРАВЛЕНО: Используем отдельное соединение для чтения
                        var cmdUsers = new SqliteCommand("SELECT Id FROM Users WHERE Username IN ('driver1', 'driver2')", conn);
                        using (var reader = cmdUsers.ExecuteReader())
                        {
                            if (reader.Read()) driver1Id = reader.GetInt32(0);
                            if (reader.Read()) driver2Id = reader.GetInt32(0);
                        }
                        // reader автоматически закрывается после using

                        using var ins = conn.CreateCommand();
                        ins.CommandText = @"
                    INSERT INTO Drivers(Name, LicenseNumber, Experience, Phone, MedicalDate, Category, UserId) VALUES
                    ('Петров Иван Сергеевич', 'AB123456', 10, '+79787211816', '2025-11-30', 'C', @driver1Id),
                    ('Сидоров Алексей Владимирович', 'CD789012', 5, '+79781122334', '2025-12-15', 'D', @driver2Id),
                    ('Козлов Михаил Петрович', 'EF345678', 7, '+79782233445', '2025-10-31', 'DE', NULL)";

                        ins.Parameters.AddWithValue("@driver1Id", driver1Id > 0 ? driver1Id : DBNull.Value);
                        ins.Parameters.AddWithValue("@driver2Id", driver2Id > 0 ? driver2Id : DBNull.Value);
                        ins.ExecuteNonQuery();
                    }
                }

                // 4. Проверяем и добавляем демо-данные для тарифов
                using (var cmdT = new SqliteCommand("SELECT COUNT(*) FROM Tariffs", conn))
                {
                    var ct = (long)cmdT.ExecuteScalar();
                    if (ct == 0)
                    {
                        using var ins = conn.CreateCommand();
                        ins.CommandText = @"
                    INSERT INTO Tariffs(Name, PricePerKm) VALUES
                    ('Городской', 10.0),
                    ('Межгород', 25.0),
                    ('Пригородный', 15.5),
                    ('Экспресс', 30.0)";
                        ins.ExecuteNonQuery();
                    }
                }

                // 5. Проверяем и добавляем демо-данные для маршрутов
                using (var cmdRoutes = new SqliteCommand("SELECT COUNT(*) FROM Routes", conn))
                {
                    var croutes = (long)cmdRoutes.ExecuteScalar();
                    if (croutes == 0)
                    {
                        // Получаем ID администратора
                        int adminId = 0;

                        // ИСПРАВЛЕНО: Используем отдельный блок для reader
                        var cmdAdmin = new SqliteCommand("SELECT Id FROM Users WHERE Username = 'admin'", conn);
                        var result = cmdAdmin.ExecuteScalar();
                        if (result != null) adminId = Convert.ToInt32(result);

                        using var ins = conn.CreateCommand();
                        ins.CommandText = @"
                    INSERT INTO Routes(Name, StartPoint, EndPoint, DistanceKm, TariffId, CreatedBy) VALUES
                    ('Маршрут 1', 'Центр', 'Станция', 12.5, 1, @adminId),
                    ('Маршрут 2', 'Север', 'Юг', 45.0, 2, @adminId),
                    ('Маршрут 3', 'Вокзал', 'Аэропорт', 28.3, 2, @adminId),
                    ('Маршрут 4', 'Центр', 'Заречье', 8.7, 1, @adminId)";

                        ins.Parameters.AddWithValue("@adminId", adminId > 0 ? adminId : DBNull.Value);
                        ins.ExecuteNonQuery();

                        // демо-данные для остановок маршрута 1
                        using var ins2 = conn.CreateCommand();
                        ins2.CommandText = @"
                    INSERT INTO RouteStops(RouteId, Ordinal, Name, DistanceFromStartKm) VALUES
                    (1, 1, 'Центр', 0.0),
                    (1, 2, 'Площадь Ленина', 3.5),
                    (1, 3, 'Улица Гагарина', 7.2),
                    (1, 4, 'Станция', 12.5)";
                        ins2.ExecuteNonQuery();

                        // остановки маршрута 2
                        using var ins3 = conn.CreateCommand();
                        ins3.CommandText = @"
                    INSERT INTO RouteStops(RouteId, Ordinal, Name, DistanceFromStartKm) VALUES
                    (2, 1, 'Северный вокзал', 0.0),
                    (2, 2, 'Заводская', 15.0),
                    (2, 3, 'Центральный рынок', 30.0),
                    (2, 4, 'Южная площадь', 45.0)";
                        ins3.ExecuteNonQuery();
                    }
                }

                // 6. Проверяем и добавляем демо-данные для заявок на рейсы
                using (var cmdR = new SqliteCommand("SELECT COUNT(*) FROM RouteRequests", conn))
                {
                    var cr = (long)cmdR.ExecuteScalar();
                    if (cr == 0)
                    {
                        // Получаем ID диспетчера
                        int dispatcherId = 0;

                        // ИСПРАВЛЕНО: Используем ExecuteScalar вместо reader
                        var cmdDisp = new SqliteCommand("SELECT Id FROM Users WHERE Username = 'dispatcher'", conn);
                        var result = cmdDisp.ExecuteScalar();
                        if (result != null) dispatcherId = Convert.ToInt32(result);

                        using var ins = conn.CreateCommand();
                        ins.CommandText = @"
                    INSERT INTO RouteRequests(StartPoint, EndPoint, StartDate, StartTime, EndDate, EndTime, BusId, DriverId, Status, Description, RouteId, CreatedBy) VALUES
                    ('Остановка А','Остановка Б','2025-11-10','12:12','2025-11-10','12:33',1,1,'Запланирован','Тестовый рейс', 1, @dispatcherId),
                    ('Остановка C','Остановка D','2025-11-11','09:00','2025-11-11','11:00',2,2,'Запланирован','Утренний рейс', 2, @dispatcherId),
                    ('Вокзал','Аэропорт','2025-11-12','14:30','2025-11-12','16:00',3,1,'Выполнен','Междугородний рейс', 3, @dispatcherId),
                    ('Центр','Заречье','2025-11-13','07:45','2025-11-13','08:30',1,2,'В пути','Утренний маршрут', 4, @dispatcherId)";

                        ins.Parameters.AddWithValue("@dispatcherId", dispatcherId > 0 ? dispatcherId : DBNull.Value);
                        ins.ExecuteNonQuery();
                    }
                }

                // 7. Проверяем и добавляем демо-данные для ТО
                using (var cmdM = new SqliteCommand("SELECT COUNT(*) FROM MaintenanceRequests", conn))
                {
                    var cm = (long)cmdM.ExecuteScalar();
                    if (cm == 0)
                    {
                        // Получаем ID механика
                        int mechanicId = 0;

                        var cmdMech = new SqliteCommand("SELECT Id FROM Users WHERE Username = 'mechanic'", conn);
                        var result = cmdMech.ExecuteScalar();
                        if (result != null) mechanicId = Convert.ToInt32(result);

                        using var ins = conn.CreateCommand();
                        ins.CommandText = @"
                    INSERT INTO MaintenanceRequests(BusId, Description, Status, StartDate, StartTime, EndDate, EndTime, CreatedBy) VALUES
                    (1, 'Плановое ТО', 'Ожидает', '2026-03-01','09:00','2026-03-01','13:00', @mechanicId),
                    (2, 'Ремонт трансмиссии', 'В работе', '2026-03-25','00:00','2026-04-08','00:00', @mechanicId),
                    (3, 'Замена масла', 'Завершено', '2025-11-01','10:00','2025-11-01','12:00', @mechanicId),
                    (4, 'Диагностика двигателя', 'Ожидает', '2025-11-15','14:00','2025-11-15','16:00', @mechanicId)";

                        ins.Parameters.AddWithValue("@mechanicId", mechanicId > 0 ? mechanicId : DBNull.Value);
                        ins.ExecuteNonQuery();
                    }
                }

                // 8. Проверяем и добавляем демо-данные для заправок
                using (var cmdFuel = new SqliteCommand("SELECT COUNT(*) FROM FuelRefills", conn))
                {
                    var cfuel = (long)cmdFuel.ExecuteScalar();
                    if (cfuel == 0)
                    {
                        // Получаем ID водителей
                        int driver1Id = 0, driver2Id = 0;

                        // ИСПРАВЛЕНО: Читаем данные в отдельных блоках
                        var cmdUsers = new SqliteCommand("SELECT Id FROM Users WHERE Username IN ('driver1', 'driver2')", conn);
                        using (var reader = cmdUsers.ExecuteReader())
                        {
                            if (reader.Read()) driver1Id = reader.GetInt32(0);
                            if (reader.Read()) driver2Id = reader.GetInt32(0);
                        }

                        using var insFuel = conn.CreateCommand();
                        insFuel.CommandText = @"
                    INSERT INTO FuelRefills (BusId, RefillDate, Liters, PricePerLiter, TotalCost, RefueledBy, Location, OdometerReading, Notes, CreatedBy) VALUES
                    (1, '2024-01-15', 100.0, 55.50, 5550.0, 'Иванов И.И.', 'АЗС №1', 125000, 'Полная заправка', @driver1Id),
                    (2, '2024-01-16', 80.0, 56.00, 4480.0, 'Петров П.П.', 'АЗС №2', 98000, 'Дозаправка', @driver2Id),
                    (3, '2024-01-17', 60.0, 55.80, 3348.0, 'Сидоров А.В.', 'АЗС №3', 50000, 'Полная заправка', @driver1Id),
                    (1, '2024-01-20', 50.0, 56.20, 2810.0, 'Иванов И.И.', 'АЗС №1', 126500, 'Дозаправка перед рейсом', @driver1Id)";

                        insFuel.Parameters.AddWithValue("@driver1Id", driver1Id > 0 ? driver1Id : DBNull.Value);
                        insFuel.Parameters.AddWithValue("@driver2Id", driver2Id > 0 ? driver2Id : DBNull.Value);
                        insFuel.ExecuteNonQuery();
                    }
                }

                // 9. Проверяем и добавляем демо-данные для путевых листов
                using (var cmdWaybills = new SqliteCommand("SELECT COUNT(*) FROM Waybills", conn))
                {
                    var cwaybills = (long)cmdWaybills.ExecuteScalar();
                    if (cwaybills == 0)
                    {
                        // Получаем ID пользователей
                        int dispatcherId = 0, driver1Id = 0;

                        // ИСПРАВЛЕНО: Читаем данные последовательно
                        var cmdUsers = new SqliteCommand("SELECT Id FROM Users WHERE Username IN ('dispatcher', 'driver1')", conn);
                        using (var reader = cmdUsers.ExecuteReader())
                        {
                            if (reader.Read()) dispatcherId = reader.GetInt32(0);
                            if (reader.Read()) driver1Id = reader.GetInt32(0);
                        }

                        using var insWaybills = conn.CreateCommand();
                        insWaybills.CommandText = @"
                    INSERT INTO Waybills (WaybillNumber, RouteRequestId, IssueDate, DriverId, BusId, 
                          StartOdometer, EndOdometer, TotalDistance, FuelConsumed, PassengersCount,
                          Status, DispatcherSignature, DriverSignature, CreatedBy, ApprovedBy) VALUES
                          ('АБ-20240115-001', 1, '2024-01-15', 1, 1, 124800, 125000, 200, 95.5, 45, 
                           'Завершен', 'Диспетчер Иванова', 'Петров И.И.', @dispatcherId, @dispatcherId),
                          ('АБ-20240116-002', 2, '2024-01-16', 2, 2, 97900, 98000, 100, 48.2, 30, 
                           'Завершен', 'Диспетчер Иванова', 'Сидоров А.В.', @dispatcherId, @dispatcherId),
                          ('АБ-20240117-003', 3, '2024-01-17', 1, 3, 49900, 50000, 100, 42.5, 20, 
                           'Создан', 'Диспетчер Иванова', 'Петров И.И.', @dispatcherId, NULL)";

                        insWaybills.Parameters.AddWithValue("@dispatcherId", dispatcherId > 0 ? dispatcherId : DBNull.Value);
                        insWaybills.Parameters.AddWithValue("@driver1Id", driver1Id > 0 ? driver1Id : DBNull.Value);
                        insWaybills.ExecuteNonQuery();
                    }
                }

                // 10. Проверяем и добавляем демо-данные для смен водителей
                using (var cmdShifts = new SqliteCommand("SELECT COUNT(*) FROM DriverShifts", conn))
                {
                    var cshifts = (long)cmdShifts.ExecuteScalar();
                    if (cshifts == 0)
                    {
                        using var insShifts = conn.CreateCommand();
                        insShifts.CommandText = @"
                    INSERT INTO DriverShifts (DriverId, StartDate, StartTime, EndDate, EndTime, Notes, CreatedAt) VALUES
                    (1, '2025-11-10', '08:00', '2025-11-10', '20:00', 'Дневная смена', '2025-11-09 17:00'),
                    (2, '2025-11-10', '20:00', '2025-11-11', '08:00', 'Ночная смена', '2025-11-09 17:00'),
                    (1, '2025-11-11', '08:00', '2025-11-11', '20:00', 'Дневная смена', '2025-11-10 17:00'),
                    (2, '2025-11-12', '08:00', '2025-11-12', '20:00', 'Дневная смена', '2025-11-11 17:00')";
                        insShifts.ExecuteNonQuery();
                    }
                }

                // 11. Проверяем и добавляем демо-данные для расписаний водителей
                using (var cmdSchedules = new SqliteCommand("SELECT COUNT(*) FROM DriverSchedules", conn))
                {
                    var cschedules = (long)cmdSchedules.ExecuteScalar();
                    if (cschedules == 0)
                    {
                        using var insSchedules = conn.CreateCommand();
                        insSchedules.CommandText = @"
                    INSERT INTO DriverSchedules (DriverId, DayOfWeek, StartTime, EndTime, Description) VALUES
                    (1, 1, '08:00', '17:00', 'Понедельник - день'),
                    (1, 2, '08:00', '17:00', 'Вторник - день'),
                    (1, 3, '08:00', '17:00', 'Среда - день'),
                    (1, 4, '08:00', '17:00', 'Четверг - день'),
                    (1, 5, '08:00', '17:00', 'Пятница - день'),
                    (2, 1, '12:00', '21:00', 'Понедельник - смена 2'),
                    (2, 2, '12:00', '21:00', 'Вторник - смена 2'),
                    (2, 3, '12:00', '21:00', 'Среда - смена 2'),
                    (2, 4, '12:00', '21:00', 'Четверг - смена 2'),
                    (2, 5, '12:00', '21:00', 'Пятница - смена 2')";
                        insSchedules.ExecuteNonQuery();
                    }
                }

                // 12. Проверяем и добавляем демо-данные для медосмотров
                using (var cmdMed = new SqliteCommand("SELECT COUNT(*) FROM MedicalChecks", conn))
                {
                    var cmed = (long)cmdMed.ExecuteScalar();
                    if (cmed == 0)
                    {
                        using var insMed = conn.CreateCommand();
                        insMed.CommandText = @"
                    INSERT INTO MedicalChecks (DriverId, CheckDate, Result) VALUES
                    (1, '2025-10-15', 'Годен'),
                    (2, '2025-09-20', 'Годен'),
                    (3, '2025-08-10', 'Годен с ограничениями'),
                    (1, '2024-10-15', 'Годен'),
                    (2, '2024-09-20', 'Годен')";
                        insMed.ExecuteNonQuery();
                    }
                }

                // 13. Добавляем демо - лог действий пользователей
                using (var cmdLog = new SqliteCommand("SELECT COUNT(*) FROM UserActivities", conn))
                {
                    var clog = (long)cmdLog.ExecuteScalar();
                    if (clog == 0)
                    {
                        using var insLog = conn.CreateCommand();
                        insLog.CommandText = @"
                    INSERT INTO UserActivities (UserId, Action, Details, Timestamp) VALUES
                    (1, 'Вход в систему', 'Успешный вход', '2025-11-09 08:30:00'),
                    (2, 'Создание заявки', 'Создана заявка на рейс #1', '2025-11-09 09:15:00'),
                    (3, 'Заправка автобуса', 'Заправлен автобус A123BC', '2025-11-09 10:00:00'),
                    (4, 'Создание путевого листа', 'Создан путевой лист АБ-20240115-001', '2025-11-09 11:30:00'),
                    (5, 'Планирование ТО', 'Запланировано ТО для автобуса B456DE', '2025-11-09 14:00:00'),
                    (1, 'Управление пользователями', 'Изменена роль пользователя newuser', '2025-11-09 15:45:00')";
                        insLog.ExecuteNonQuery();
                    }
                }

                System.Diagnostics.Debug.WriteLine("База данных успешно инициализирована с демо-данными");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка заполнения демо-данных: {ex.Message}");
                throw;
            }
        }

        // Метод для очистки всех таблиц (для отладки)
        public static void ClearAllData()
        {
            using var conn = new SqliteConnection(connectionString);
            conn.Open();

            string[] tables = {
                "UserActivities", "Waybills", "FuelRefills", "MedicalChecks",
                "DriverSchedules", "DriverShifts", "MaintenanceRequests",
                "RouteRequests", "RouteStops", "Routes", "Tariffs",
                "Drivers", "Buses", "Users"
            };

            foreach (var table in tables)
            {
                try
                {
                    using var cmd = new SqliteCommand($"DELETE FROM {table}", conn);
                    cmd.ExecuteNonQuery();
                }
                catch { }
            }

            // Переинициализируем базу данных
            Initialize();
        }

        // Метод для резервного копирования базы данных
        public static void BackupDatabase(string backupPath)
        {
            if (File.Exists("Data/autobusy.db"))
            {
                File.Copy("Data/autobusy.db", backupPath, true);
            }
        }

        // Метод для восстановления базы данных из резервной копии
        public static void RestoreDatabase(string backupPath)
        {
            if (File.Exists(backupPath))
            {
                File.Copy(backupPath, "Data/autobusy.db", true);
            }
        }
    }
}