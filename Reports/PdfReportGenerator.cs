using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;

namespace Avtobusy.Reports
{
    public static class PdfReportGenerator
    {
        private const string connectionString = "Data Source=Data/autobusy.db";

        static PdfReportGenerator()
        {
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public static void GenerateReport(string reportType)
        {
            try
            {
                string fileName = GetReportFileName(reportType);
                string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                string reportsFolder = Path.Combine(desktopPath, "Отчеты_автопарк");

                if (!Directory.Exists(reportsFolder))
                    Directory.CreateDirectory(reportsFolder);

                string filePath = Path.Combine(reportsFolder, fileName);

                // Генерируем отчет в зависимости от типа
                switch (reportType.ToLower())
                {
                    case "buses":
                        GenerateBusesReport(filePath);
                        break;
                    case "drivers":
                        GenerateDriversReport(filePath);
                        break;
                    case "trips":
                        GenerateTripsReport(filePath);
                        break;
                    case "maintenance":
                        GenerateMaintenanceReport(filePath);
                        break;
                    case "fuel":
                        GenerateFuelReport(filePath);
                        break;
                    case "waybills":
                        GenerateWaybillsReport(filePath);
                        break;
                    case "general":
                        GenerateGeneralReport(filePath);
                        break;
                    default:
                        MessageBox.Show($"Неизвестный тип отчета: {reportType}", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                }

                OpenPdfFile(filePath, fileName);

                MessageBox.Show($"Отчет успешно сформирован:\n{filePath}", "Готово",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static string GetReportFileName(string reportType)
        {
            string timestamp = DateTime.Now.ToString("dd-MM-yyyy_HHmm");
            return reportType.ToLower() switch
            {
                "buses" => $"Автобусы_{timestamp}.pdf",
                "drivers" => $"Водители_{timestamp}.pdf",
                "trips" => $"Рейсы_{timestamp}.pdf",
                "maintenance" => $"ТО_{timestamp}.pdf",
                "fuel" => $"Топливо_{timestamp}.pdf",
                "waybills" => $"Путевые_листы_{timestamp}.pdf",
                "general" => $"Общий_отчет_{timestamp}.pdf",
                _ => $"Отчет_{timestamp}.pdf"
            };
        }

        private static void OpenPdfFile(string filePath, string fileName)
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = filePath,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Файл создан, но не удалось открыть автоматически:\n{filePath}\n\nОшибка: {ex.Message}",
                    "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // ============ ОТЧЕТ ПО АВТОБУСАМ ============
        private static void GenerateBusesReport(string filePath)
        {
            var buses = LoadBusesData();

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(0.5f, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(8));

                    page.Header()
                        .AlignCenter()
                        .Text("ОТЧЕТ ПО АВТОБУСАМ")
                        .SemiBold().FontSize(16).FontColor(Colors.Blue.Medium);

                    page.Content()
                        .PaddingVertical(0.3f, Unit.Centimetre)
                        .Column(column =>
                        {
                            column.Spacing(10);

                            // Статистика
                            column.Item().Component(new BusesStatisticsComponent(buses));

                            // Таблица
                            column.Item().Component(new BusesTableComponent(buses));
                        });

                    page.Footer()
                        .AlignCenter()
                        .Text(x =>
                        {
                            x.Span("Страница ");
                            x.CurrentPageNumber();
                            x.Span(" из ");
                            x.TotalPages();
                            x.Span(" • " + DateTime.Now.ToString("dd.MM.yyyy HH:mm"));
                        });
                });
            });

            document.GeneratePdf(filePath);
        }

        private static List<BusReportData> LoadBusesData()
        {
            var buses = new List<BusReportData>();

            using (var conn = new SqliteConnection(connectionString))
            {
                conn.Open();
                var sql = @"
                    SELECT 
                        Number,
                        Model,
                        Capacity,
                        Mileage,
                        CurrentOdometer,
                        FuelTankCapacity,
                        CurrentFuelLevel,
                        FuelType
                    FROM Buses
                    ORDER BY Number";

                var cmd = new SqliteCommand(sql, conn);
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        buses.Add(new BusReportData
                        {
                            Number = reader.IsDBNull(0) ? "Н/Д" : reader.GetString(0),
                            Model = reader.IsDBNull(1) ? "Н/Д" : reader.GetString(1),
                            Capacity = reader.IsDBNull(2) ? 0 : reader.GetInt32(2),
                            Mileage = reader.IsDBNull(3) ? 0 : reader.GetDouble(3),
                            CurrentOdometer = reader.IsDBNull(4) ? 0 : reader.GetDouble(4),
                            FuelTankCapacity = reader.IsDBNull(5) ? 0 : reader.GetDouble(5),
                            CurrentFuelLevel = reader.IsDBNull(6) ? 0 : reader.GetDouble(6),
                            FuelType = reader.IsDBNull(7) ? "Н/Д" : reader.GetString(7)
                        });
                    }
                }
            }

            return buses;
        }

        private class BusReportData
        {
            public string Number { get; set; } = "";
            public string Model { get; set; } = "";
            public int Capacity { get; set; }
            public double Mileage { get; set; }
            public double CurrentOdometer { get; set; }
            public double FuelTankCapacity { get; set; }
            public double CurrentFuelLevel { get; set; }
            public string FuelType { get; set; } = "";
            public double FuelPercentage => FuelTankCapacity > 0 ? (CurrentFuelLevel / FuelTankCapacity) * 100 : 0;
        }

        private class BusesStatisticsComponent : IComponent
        {
            private readonly List<BusReportData> _buses;

            public BusesStatisticsComponent(List<BusReportData> buses)
            {
                _buses = buses;
            }

            public void Compose(IContainer container)
            {
                var total = _buses.Count;
                var totalCapacity = _buses.Sum(b => b.Capacity);
                var avgOdometer = _buses.Any() ? _buses.Average(b => b.CurrentOdometer) : 0;
                var totalFuel = _buses.Sum(b => b.CurrentFuelLevel);

                container.Background(Colors.Grey.Lighten1)
                    .Padding(8)
                    .Column(column =>
                    {
                        column.Spacing(4);

                        column.Item().Text("СТАТИСТИКА АВТОБУСОВ").Bold().FontSize(10);

                        column.Item().Grid(grid =>
                        {
                            grid.Columns(4);
                            grid.Spacing(4);

                            grid.Item().Background(Colors.White).Padding(4).Text($"Всего: {total}").Bold().FontSize(8);
                            grid.Item().Background(Colors.White).Padding(4).Text($"Мест: {totalCapacity}").FontColor(Colors.Blue.Medium).FontSize(8);
                            grid.Item().Background(Colors.White).Padding(4).Text($"Средний пробег: {avgOdometer:N0} км").FontColor(Colors.Green.Medium).FontSize(8);
                            grid.Item().Background(Colors.White).Padding(4).Text($"Топливо: {totalFuel:N1} л").FontColor(Colors.Orange.Medium).FontSize(8);
                        });
                    });
            }
        }

        private class BusesTableComponent : IComponent
        {
            private readonly List<BusReportData> _buses;

            public BusesTableComponent(List<BusReportData> buses)
            {
                _buses = buses;
            }

            public void Compose(IContainer container)
            {
                container.Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(50);   // Номер
                        columns.ConstantColumn(80);   // Модель
                        columns.ConstantColumn(40);   // Мест
                        columns.ConstantColumn(55);   // Пробег
                        columns.ConstantColumn(55);   // Текущий пробег
                        columns.ConstantColumn(45);   // Бак
                        columns.ConstantColumn(50);   // Топливо
                        columns.ConstantColumn(55);   // Заправка %
                        columns.ConstantColumn(55);   // Тип топлива
                    });

                    // Заголовок таблицы
                    table.Header(header =>
                    {
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Номер").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Модель").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Мест").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Пробег").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Тек.пробег").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Бак, л").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Топливо, л").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Заправка").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Тип топл.").FontColor(Colors.White).Bold().FontSize(7);
                    });

                    // Данные
                    foreach (var bus in _buses)
                    {
                        var fuelColor = bus.FuelPercentage switch
                        {
                            > 75 => Colors.Green.Lighten1,
                            > 30 => Colors.Orange.Lighten1,
                            _ => Colors.Red.Lighten1
                        };

                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(bus.Number).Bold().FontSize(6);
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(bus.Model).FontSize(6);
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(bus.Capacity.ToString()).FontSize(6).AlignCenter();
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(bus.Mileage.ToString("N0")).FontSize(6).AlignRight();
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(bus.CurrentOdometer.ToString("N0")).FontSize(6).AlignRight();
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(bus.FuelTankCapacity.ToString("N0")).FontSize(6).AlignRight();
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(bus.CurrentFuelLevel.ToString("N1")).FontSize(6).AlignRight();
                        table.Cell().Background(fuelColor).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text($"{bus.FuelPercentage:N1}%").FontSize(6).AlignCenter().Bold();
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(bus.FuelType).FontSize(6).AlignCenter();
                    }
                });
            }
        }

        // ============ ОТЧЕТ ПО ВОДИТЕЛЯМ ============
        private static void GenerateDriversReport(string filePath)
        {
            var drivers = LoadDriversData();

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(0.5f, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(8));

                    page.Header()
                        .AlignCenter()
                        .Text("ОТЧЕТ ПО ВОДИТЕЛЯМ")
                        .SemiBold().FontSize(16).FontColor(Colors.Blue.Medium);

                    page.Content()
                        .PaddingVertical(0.3f, Unit.Centimetre)
                        .Column(column =>
                        {
                            column.Spacing(10);
                            column.Item().Component(new DriversTableComponent(drivers));
                        });

                    page.Footer()
                        .AlignCenter()
                        .Text(x =>
                        {
                            x.Span("Страница ");
                            x.CurrentPageNumber();
                            x.Span(" из ");
                            x.TotalPages();
                            x.Span(" • " + DateTime.Now.ToString("dd.MM.yyyy HH:mm"));
                        });
                });
            });

            document.GeneratePdf(filePath);
        }

        private static List<DriverReportData> LoadDriversData()
        {
            var drivers = new List<DriverReportData>();

            using (var conn = new SqliteConnection(connectionString))
            {
                conn.Open();
                var sql = @"
                    SELECT 
                        Name,
                        LicenseNumber,
                        Experience,
                        Phone,
                        Category,
                        MedicalDate
                    FROM Drivers
                    ORDER BY Name";

                var cmd = new SqliteCommand(sql, conn);
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        drivers.Add(new DriverReportData
                        {
                            Name = reader.IsDBNull(0) ? "Н/Д" : reader.GetString(0),
                            LicenseNumber = reader.IsDBNull(1) ? "Н/Д" : reader.GetString(1),
                            Experience = reader.IsDBNull(2) ? 0 : reader.GetInt32(2),
                            Phone = reader.IsDBNull(3) ? "Н/Д" : reader.GetString(3),
                            Category = reader.IsDBNull(4) ? "Н/Д" : reader.GetString(4),
                            MedicalDate = reader.IsDBNull(5) ? "" : reader.GetString(5)
                        });
                    }
                }
            }

            return drivers;
        }

        private class DriverReportData
        {
            public string Name { get; set; } = "";
            public string LicenseNumber { get; set; } = "";
            public int Experience { get; set; }
            public string Phone { get; set; } = "";
            public string Category { get; set; } = "";
            public string MedicalDate { get; set; } = "";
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

        private class DriversTableComponent : IComponent
        {
            private readonly List<DriverReportData> _drivers;

            public DriversTableComponent(List<DriverReportData> drivers)
            {
                _drivers = drivers;
            }

            public void Compose(IContainer container)
            {
                container.Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(100);   // ФИО
                        columns.ConstantColumn(70);    // Права
                        columns.ConstantColumn(40);    // Стаж
                        columns.ConstantColumn(80);    // Телефон
                        columns.ConstantColumn(50);    // Категория
                        columns.ConstantColumn(70);    // Медосмотр
                        columns.ConstantColumn(60);    // Статус
                    });

                    // Заголовок таблицы
                    table.Header(header =>
                    {
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("ФИО").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Номер прав").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Стаж").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Телефон").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Категория").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Медосмотр до").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Статус").FontColor(Colors.White).Bold().FontSize(7);
                    });

                    // Данные
                    foreach (var driver in _drivers)
                    {
                        var statusColor = driver.IsMedicalValid ? Colors.Green.Lighten1 : Colors.Red.Lighten1;
                        var statusText = driver.IsMedicalValid ? "Годен" : "Просрочен";

                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(driver.Name).Bold().FontSize(6);
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(driver.LicenseNumber).FontSize(6);
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text($"{driver.Experience} лет").FontSize(6).AlignCenter();
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(driver.Phone).FontSize(6);
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(driver.Category).FontSize(6).AlignCenter();
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(driver.MedicalDate).FontSize(6);
                        table.Cell().Background(statusColor).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(statusText).FontSize(6).AlignCenter().Bold();
                    }
                });
            }
        }

        // ============ ОТЧЕТ ПО РЕЙСАМ ============
        private static void GenerateTripsReport(string filePath)
        {
            var trips = LoadTripsData();

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(0.5f, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(8));

                    page.Header()
                        .AlignCenter()
                        .Text("ОТЧЕТ ПО РЕЙСАМ")
                        .SemiBold().FontSize(16).FontColor(Colors.Blue.Medium);

                    page.Content()
                        .PaddingVertical(0.3f, Unit.Centimetre)
                        .Column(column =>
                        {
                            column.Spacing(10);
                            column.Item().Component(new TripsTableComponent(trips));
                        });

                    page.Footer()
                        .AlignCenter()
                        .Text(x =>
                        {
                            x.Span("Страница ");
                            x.CurrentPageNumber();
                            x.Span(" из ");
                            x.TotalPages();
                            x.Span(" • " + DateTime.Now.ToString("dd.MM.yyyy HH:mm"));
                        });
                });
            });

            document.GeneratePdf(filePath);
        }

        private static List<TripReportData> LoadTripsData()
        {
            var trips = new List<TripReportData>();

            using (var conn = new SqliteConnection(connectionString))
            {
                conn.Open();
                var sql = @"
                    SELECT 
                        rr.StartDate,
                        rr.StartTime,
                        rr.EndDate,
                        rr.EndTime,
                        b.Number as BusNumber,
                        d.Name as DriverName,
                        rr.StartPoint,
                        rr.EndPoint,
                        rr.Status,
                        r.Name as RouteName
                    FROM RouteRequests rr
                    LEFT JOIN Buses b ON rr.BusId = b.Id
                    LEFT JOIN Drivers d ON rr.DriverId = d.Id
                    LEFT JOIN Routes r ON rr.RouteId = r.Id
                    ORDER BY rr.StartDate DESC, rr.StartTime DESC";

                var cmd = new SqliteCommand(sql, conn);
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        trips.Add(new TripReportData
                        {
                            StartDate = reader.IsDBNull(0) ? "" : reader.GetString(0),
                            StartTime = reader.IsDBNull(1) ? "" : reader.GetString(1),
                            EndDate = reader.IsDBNull(2) ? "" : reader.GetString(2),
                            EndTime = reader.IsDBNull(3) ? "" : reader.GetString(3),
                            BusNumber = reader.IsDBNull(4) ? "Не назначен" : reader.GetString(4),
                            DriverName = reader.IsDBNull(5) ? "Не назначен" : reader.GetString(5),
                            StartPoint = reader.IsDBNull(6) ? "" : reader.GetString(6),
                            EndPoint = reader.IsDBNull(7) ? "" : reader.GetString(7),
                            Status = reader.IsDBNull(8) ? "Не указан" : reader.GetString(8),
                            RouteName = reader.IsDBNull(9) ? "" : reader.GetString(9)
                        });
                    }
                }
            }

            return trips;
        }

        private class TripReportData
        {
            public string StartDate { get; set; } = "";
            public string StartTime { get; set; } = "";
            public string EndDate { get; set; } = "";
            public string EndTime { get; set; } = "";
            public string BusNumber { get; set; } = "";
            public string DriverName { get; set; } = "";
            public string StartPoint { get; set; } = "";
            public string EndPoint { get; set; } = "";
            public string Status { get; set; } = "";
            public string RouteName { get; set; } = "";
        }

        private class TripsTableComponent : IComponent
        {
            private readonly List<TripReportData> _trips;

            public TripsTableComponent(List<TripReportData> trips)
            {
                _trips = trips;
            }

            public void Compose(IContainer container)
            {
                container.Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(60);   // Дата нач.
                        columns.ConstantColumn(45);   // Время нач.
                        columns.ConstantColumn(60);   // Дата окон.
                        columns.ConstantColumn(45);   // Время окон.
                        columns.ConstantColumn(55);   // Автобус
                        columns.ConstantColumn(80);   // Водитель
                        columns.ConstantColumn(70);   // Откуда
                        columns.ConstantColumn(70);   // Куда
                        columns.ConstantColumn(65);   // Маршрут
                        columns.ConstantColumn(60);   // Статус
                    });

                    // Заголовок таблицы
                    table.Header(header =>
                    {
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Дата нач.").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Время нач.").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Дата окон.").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Время окон.").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Автобус").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Водитель").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Откуда").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Куда").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Маршрут").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Статус").FontColor(Colors.White).Bold().FontSize(7);
                    });

                    // Данные
                    foreach (var trip in _trips)
                    {
                        var statusColor = trip.Status switch
                        {
                            "Выполнен" => Colors.Green.Lighten1,
                            "В пути" => Colors.Blue.Lighten1,
                            "Запланирован" => Colors.Orange.Lighten1,
                            "Отменен" => Colors.Red.Lighten1,
                            _ => Colors.Grey.Lighten1
                        };

                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(trip.StartDate).FontSize(6);
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(trip.StartTime).FontSize(6);
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(trip.EndDate).FontSize(6);
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(trip.EndTime).FontSize(6);
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(trip.BusNumber).FontSize(6);
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(trip.DriverName).FontSize(6);
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(trip.StartPoint).FontSize(6);
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(trip.EndPoint).FontSize(6);
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(trip.RouteName).FontSize(6);
                        table.Cell().Background(statusColor).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(trip.Status).FontSize(6).AlignCenter().Bold();
                    }
                });
            }
        }

        // ============ ОТЧЕТ ПО ТО ============
        private static void GenerateMaintenanceReport(string filePath)
        {
            var maintenance = LoadMaintenanceData();

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(0.5f, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(8));

                    page.Header()
                        .AlignCenter()
                        .Text("ОТЧЕТ ПО ТЕХОБСЛУЖИВАНИЮ")
                        .SemiBold().FontSize(16).FontColor(Colors.Blue.Medium);

                    page.Content()
                        .PaddingVertical(0.3f, Unit.Centimetre)
                        .Column(column =>
                        {
                            column.Spacing(10);
                            column.Item().Component(new MaintenanceTableComponent(maintenance));
                        });

                    page.Footer()
                        .AlignCenter()
                        .Text(x =>
                        {
                            x.Span("Страница ");
                            x.CurrentPageNumber();
                            x.Span(" из ");
                            x.TotalPages();
                            x.Span(" • " + DateTime.Now.ToString("dd.MM.yyyy HH:mm"));
                        });
                });
            });

            document.GeneratePdf(filePath);
        }

        private static List<MaintenanceReportData> LoadMaintenanceData()
        {
            var maintenance = new List<MaintenanceReportData>();

            using (var conn = new SqliteConnection(connectionString))
            {
                conn.Open();
                var sql = @"
                    SELECT 
                        mr.StartDate,
                        mr.StartTime,
                        mr.EndDate,
                        mr.EndTime,
                        b.Number as BusNumber,
                        mr.Description,
                        mr.Status
                    FROM MaintenanceRequests mr
                    LEFT JOIN Buses b ON mr.BusId = b.Id
                    ORDER BY mr.StartDate DESC";

                var cmd = new SqliteCommand(sql, conn);
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        maintenance.Add(new MaintenanceReportData
                        {
                            StartDate = reader.IsDBNull(0) ? "" : reader.GetString(0),
                            StartTime = reader.IsDBNull(1) ? "" : reader.GetString(1),
                            EndDate = reader.IsDBNull(2) ? "" : reader.GetString(2),
                            EndTime = reader.IsDBNull(3) ? "" : reader.GetString(3),
                            BusNumber = reader.IsDBNull(4) ? "Не назначен" : reader.GetString(4),
                            Description = reader.IsDBNull(5) ? "" : reader.GetString(5),
                            Status = reader.IsDBNull(6) ? "Не указан" : reader.GetString(6)
                        });
                    }
                }
            }

            return maintenance;
        }

        private class MaintenanceReportData
        {
            public string StartDate { get; set; } = "";
            public string StartTime { get; set; } = "";
            public string EndDate { get; set; } = "";
            public string EndTime { get; set; } = "";
            public string BusNumber { get; set; } = "";
            public string Description { get; set; } = "";
            public string Status { get; set; } = "";
        }

        private class MaintenanceTableComponent : IComponent
        {
            private readonly List<MaintenanceReportData> _maintenance;

            public MaintenanceTableComponent(List<MaintenanceReportData> maintenance)
            {
                _maintenance = maintenance;
            }

            public void Compose(IContainer container)
            {
                container.Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(60);   // Дата нач.
                        columns.ConstantColumn(45);   // Время нач.
                        columns.ConstantColumn(60);   // Дата окон.
                        columns.ConstantColumn(45);   // Время окон.
                        columns.ConstantColumn(55);   // Автобус
                        columns.ConstantColumn(150);  // Описание
                        columns.ConstantColumn(70);   // Статус
                    });

                    // Заголовок таблицы
                    table.Header(header =>
                    {
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Дата нач.").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Время нач.").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Дата окон.").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Время окон.").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Автобус").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Описание работ").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Статус").FontColor(Colors.White).Bold().FontSize(7);
                    });

                    // Данные
                    foreach (var item in _maintenance)
                    {
                        var statusColor = item.Status switch
                        {
                            "Завершено" => Colors.Green.Lighten1,
                            "В работе" => Colors.Blue.Lighten1,
                            "Ожидает" => Colors.Orange.Lighten1,
                            "Отменено" => Colors.Red.Lighten1,
                            _ => Colors.Grey.Lighten1
                        };

                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(item.StartDate).FontSize(6);
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(item.StartTime).FontSize(6);
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(item.EndDate).FontSize(6);
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(item.EndTime).FontSize(6);
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(item.BusNumber).FontSize(6);
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(item.Description).FontSize(6);
                        table.Cell().Background(statusColor).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(item.Status).FontSize(6).AlignCenter().Bold();
                    }
                });
            }
        }

        // ============ ОТЧЕТ ПО ТОПЛИВУ ============
        private static void GenerateFuelReport(string filePath)
        {
            var refills = LoadFuelData();

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(0.5f, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(8));

                    page.Header()
                        .AlignCenter()
                        .Text("ОТЧЕТ ПО УЧЕТУ ТОПЛИВА")
                        .SemiBold().FontSize(16).FontColor(Colors.Blue.Medium);

                    page.Content()
                        .PaddingVertical(0.3f, Unit.Centimetre)
                        .Column(column =>
                        {
                            column.Spacing(10);
                            column.Item().Component(new FuelTableComponent(refills));
                        });

                    page.Footer()
                        .AlignCenter()
                        .Text(x =>
                        {
                            x.Span("Страница ");
                            x.CurrentPageNumber();
                            x.Span(" из ");
                            x.TotalPages();
                            x.Span(" • " + DateTime.Now.ToString("dd.MM.yyyy HH:mm"));
                        });
                });
            });

            document.GeneratePdf(filePath);
        }

        private static List<FuelReportData> LoadFuelData()
        {
            var refills = new List<FuelReportData>();

            using (var conn = new SqliteConnection(connectionString))
            {
                conn.Open();
                var sql = @"
                    SELECT 
                        fr.RefillDate,
                        b.Number as BusNumber,
                        fr.Liters,
                        fr.PricePerLiter,
                        fr.TotalCost,
                        fr.Location,
                        fr.OdometerReading
                    FROM FuelRefills fr
                    LEFT JOIN Buses b ON fr.BusId = b.Id
                    ORDER BY fr.RefillDate DESC";

                var cmd = new SqliteCommand(sql, conn);
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        refills.Add(new FuelReportData
                        {
                            RefillDate = reader.IsDBNull(0) ? "" : reader.GetString(0),
                            BusNumber = reader.IsDBNull(1) ? "Не назначен" : reader.GetString(1),
                            Liters = reader.IsDBNull(2) ? 0 : reader.GetDouble(2),
                            PricePerLiter = reader.IsDBNull(3) ? 0 : reader.GetDouble(3),
                            TotalCost = reader.IsDBNull(4) ? 0 : reader.GetDouble(4),
                            Location = reader.IsDBNull(5) ? "" : reader.GetString(5),
                            OdometerReading = reader.IsDBNull(6) ? 0 : reader.GetDouble(6)
                        });
                    }
                }
            }

            return refills;
        }

        private class FuelReportData
        {
            public string RefillDate { get; set; } = "";
            public string BusNumber { get; set; } = "";
            public double Liters { get; set; }
            public double PricePerLiter { get; set; }
            public double TotalCost { get; set; }
            public string Location { get; set; } = "";
            public double OdometerReading { get; set; }
        }

        private class FuelTableComponent : IComponent
        {
            private readonly List<FuelReportData> _refills;

            public FuelTableComponent(List<FuelReportData> refills)
            {
                _refills = refills;
            }

            public void Compose(IContainer container)
            {
                container.Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(70);   // Дата
                        columns.ConstantColumn(60);   // Автобус
                        columns.ConstantColumn(50);   // Литры
                        columns.ConstantColumn(55);   // Цена/л
                        columns.ConstantColumn(65);   // Сумма
                        columns.ConstantColumn(80);   // Место
                        columns.ConstantColumn(70);   // Пробег
                    });

                    // Заголовок таблицы
                    table.Header(header =>
                    {
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Дата").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Автобус").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Литры").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Цена/л").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Сумма").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Место").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Пробег, км").FontColor(Colors.White).Bold().FontSize(7);
                    });

                    // Данные
                    foreach (var refill in _refills)
                    {
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(refill.RefillDate).FontSize(6);
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(refill.BusNumber).FontSize(6);
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(refill.Liters.ToString("N1")).FontSize(6).AlignRight();
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(refill.PricePerLiter.ToString("N2")).FontSize(6).AlignRight();
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(refill.TotalCost.ToString("N2")).FontSize(6).AlignRight();
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(refill.Location).FontSize(6);
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(refill.OdometerReading.ToString("N0")).FontSize(6).AlignRight();
                    }
                });

                // Статистика
                if (_refills.Any())
                {
                    var totalLiters = _refills.Sum(r => r.Liters);
                    var totalCost = _refills.Sum(r => r.TotalCost);
                    var avgPrice = totalLiters > 0 ? totalCost / totalLiters : 0;

                    var statsText = $"СТАТИСТИКА: Всего заправок: {_refills.Count}, " +
                                   $"Объем топлива: {totalLiters:N1} л, " +
                                   $"Общая стоимость: {totalCost:N2} руб., " +
                                   $"Средняя цена за литр: {avgPrice:N2} руб.";

                    container.PaddingTop(10)
                        .Background(Colors.Grey.Lighten1)
                        .Padding(8)
                        .Text(statsText)
                        .Bold().FontSize(8);
                }
            }
        }

        // ============ ОТЧЕТ ПО ПУТЕВЫМ ЛИСТАМ ============
        private static void GenerateWaybillsReport(string filePath)
        {
            var waybills = LoadWaybillsData();

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(0.5f, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(8));

                    page.Header()
                        .AlignCenter()
                        .Text("ОТЧЕТ ПО ПУТЕВЫМ ЛИСТАМ")
                        .SemiBold().FontSize(16).FontColor(Colors.Blue.Medium);

                    page.Content()
                        .PaddingVertical(0.3f, Unit.Centimetre)
                        .Column(column =>
                        {
                            column.Spacing(10);
                            column.Item().Component(new WaybillsTableComponent(waybills));
                        });

                    page.Footer()
                        .AlignCenter()
                        .Text(x =>
                        {
                            x.Span("Страница ");
                            x.CurrentPageNumber();
                            x.Span(" из ");
                            x.TotalPages();
                            x.Span(" • " + DateTime.Now.ToString("dd.MM.yyyy HH:mm"));
                        });
                });
            });

            document.GeneratePdf(filePath);
        }

        private static List<WaybillReportData> LoadWaybillsData()
        {
            var waybills = new List<WaybillReportData>();

            using (var conn = new SqliteConnection(connectionString))
            {
                conn.Open();
                var sql = @"
                    SELECT 
                        w.WaybillNumber,
                        w.IssueDate,
                        d.Name as DriverName,
                        b.Number as BusNumber,
                        w.StartOdometer,
                        w.EndOdometer,
                        w.FuelConsumed,
                        w.PassengersCount,
                        w.Status
                    FROM Waybills w
                    LEFT JOIN Drivers d ON w.DriverId = d.Id
                    LEFT JOIN Buses b ON w.BusId = b.Id
                    ORDER BY w.IssueDate DESC";

                var cmd = new SqliteCommand(sql, conn);
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        waybills.Add(new WaybillReportData
                        {
                            WaybillNumber = reader.IsDBNull(0) ? "" : reader.GetString(0),
                            IssueDate = reader.IsDBNull(1) ? "" : reader.GetString(1),
                            DriverName = reader.IsDBNull(2) ? "Не назначен" : reader.GetString(2),
                            BusNumber = reader.IsDBNull(3) ? "Не назначен" : reader.GetString(3),
                            StartOdometer = reader.IsDBNull(4) ? 0 : reader.GetDouble(4),
                            EndOdometer = reader.IsDBNull(5) ? 0 : reader.GetDouble(5),
                            FuelConsumed = reader.IsDBNull(6) ? 0 : reader.GetDouble(6),
                            PassengersCount = reader.IsDBNull(7) ? 0 : reader.GetInt32(7),
                            Status = reader.IsDBNull(8) ? "Не указан" : reader.GetString(8)
                        });
                    }
                }
            }

            return waybills;
        }

        private class WaybillReportData
        {
            public string WaybillNumber { get; set; } = "";
            public string IssueDate { get; set; } = "";
            public string DriverName { get; set; } = "";
            public string BusNumber { get; set; } = "";
            public double StartOdometer { get; set; }
            public double EndOdometer { get; set; }
            public double FuelConsumed { get; set; }
            public int PassengersCount { get; set; }
            public string Status { get; set; } = "";
            public double Distance => EndOdometer - StartOdometer;
            public double ConsumptionPer100Km => Distance > 0 ? (FuelConsumed / Distance) * 100 : 0;
        }

        private class WaybillsTableComponent : IComponent
        {
            private readonly List<WaybillReportData> _waybills;

            public WaybillsTableComponent(List<WaybillReportData> waybills)
            {
                _waybills = waybills;
            }

            public void Compose(IContainer container)
            {
                container.Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(80);   // Номер
                        columns.ConstantColumn(60);   // Дата
                        columns.ConstantColumn(80);   // Водитель
                        columns.ConstantColumn(60);   // Автобус
                        columns.ConstantColumn(55);   // Начало, км
                        columns.ConstantColumn(55);   // Конец, км
                        columns.ConstantColumn(50);   // Пробег
                        columns.ConstantColumn(50);   // Топливо
                        columns.ConstantColumn(50);   // Пассажиры
                        columns.ConstantColumn(55);   // Расход
                        columns.ConstantColumn(60);   // Статус
                    });

                    // Заголовок таблицы
                    table.Header(header =>
                    {
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Номер").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Дата").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Водитель").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Автобус").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Начало").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Конец").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Пробег").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Топливо").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Пасс.").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Расход").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(Colors.Blue.Medium).Padding(2).Text("Статус").FontColor(Colors.White).Bold().FontSize(7);
                    });

                    // Данные
                    foreach (var waybill in _waybills)
                    {
                        var statusColor = waybill.Status switch
                        {
                            "Завершен" => Colors.Green.Lighten1,
                            "В работе" => Colors.Blue.Lighten1,
                            "Создан" => Colors.Orange.Lighten1,
                            "Отменен" => Colors.Red.Lighten1,
                            _ => Colors.Grey.Lighten1
                        };

                        var consumptionColor = waybill.ConsumptionPer100Km switch
                        {
                            < 20 => Colors.Green.Lighten1,
                            < 30 => Colors.Yellow.Lighten1,
                            _ => Colors.Orange.Lighten1
                        };

                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(waybill.WaybillNumber).Bold().FontSize(6);
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(waybill.IssueDate).FontSize(6);
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(waybill.DriverName).FontSize(6);
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(waybill.BusNumber).FontSize(6);
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(waybill.StartOdometer.ToString("N0")).FontSize(6).AlignRight();
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(waybill.EndOdometer.ToString("N0")).FontSize(6).AlignRight();
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(waybill.Distance.ToString("N1")).FontSize(6).AlignRight();
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(waybill.FuelConsumed.ToString("N1")).FontSize(6).AlignRight();
                        table.Cell().Background(Colors.White).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(waybill.PassengersCount.ToString()).FontSize(6).AlignRight();
                        table.Cell().Background(consumptionColor).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(waybill.ConsumptionPer100Km.ToString("N1")).FontSize(6).AlignCenter().Bold();
                        table.Cell().Background(statusColor).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(2).Text(waybill.Status).FontSize(6).AlignCenter().Bold();
                    }
                });

                // Статистика
                if (_waybills.Any())
                {
                    var totalDistance = _waybills.Sum(w => w.Distance);
                    var totalFuel = _waybills.Sum(w => w.FuelConsumed);
                    var totalPassengers = _waybills.Sum(w => w.PassengersCount);
                    var avgConsumption = totalDistance > 0 ? (totalFuel / totalDistance) * 100 : 0;

                    var statsText = $"СТАТИСТИКА: Всего путевых листов: {_waybills.Count}, " +
                                   $"Общий пробег: {totalDistance:N1} км, " +
                                   $"Общий расход топлива: {totalFuel:N1} л, " +
                                   $"Средний расход: {avgConsumption:N2} л/100км, " +
                                   $"Пассажиров перевезено: {totalPassengers}";

                    container.PaddingTop(10)
                        .Background(Colors.Grey.Lighten1)
                        .Padding(8)
                        .Text(statsText)
                        .Bold().FontSize(8);
                }
            }
        }

        // ============ ОБЩИЙ ОТЧЕТ ============
        private static void GenerateGeneralReport(string filePath)
        {
            var stats = LoadGeneralStatistics();

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Portrait());
                    page.Margin(1, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(10));

                    page.Header()
                        .AlignCenter()
                        .Text("ОБЩИЙ ОТЧЕТ ПО СИСТЕМЕ")
                        .SemiBold().FontSize(20).FontColor(Colors.Blue.Medium);

                    page.Content()
                        .PaddingVertical(0.5f, Unit.Centimetre)
                        .Column(column =>
                        {
                            column.Spacing(15);
                            column.Item().Component(new GeneralStatsComponent(stats));
                        });

                    page.Footer()
                        .AlignCenter()
                        .Text("Отчет сформирован: " + DateTime.Now.ToString("dd.MM.yyyy HH:mm"))
                        .FontSize(8);
                });
            });

            document.GeneratePdf(filePath);
        }

        private static GeneralStatistics LoadGeneralStatistics()
        {
            var stats = new GeneralStatistics();

            using (var conn = new SqliteConnection(connectionString))
            {
                conn.Open();

                // Основная статистика
                var sql = @"
                    SELECT 
                        (SELECT COUNT(*) FROM Buses) as BusCount,
                        (SELECT COUNT(*) FROM Drivers) as DriverCount,
                        (SELECT COUNT(*) FROM RouteRequests) as TotalTrips,
                        (SELECT COUNT(*) FROM RouteRequests WHERE Status = 'Выполнен') as CompletedTrips,
                        (SELECT COUNT(*) FROM MaintenanceRequests) as MaintenanceCount,
                        (SELECT COUNT(*) FROM Users WHERE IsActive = 1) as ActiveUsers,
                        (SELECT COUNT(*) FROM Waybills) as WaybillsCount,
                        (SELECT SUM(FuelConsumed) FROM Waybills) as TotalFuel,
                        (SELECT SUM(PassengersCount) FROM Waybills) as TotalPassengers,
                        (SELECT SUM(TotalCost) FROM FuelRefills) as FuelCost,
                        (SELECT COUNT(*) FROM FuelRefills) as RefillsCount";

                using (var cmd = new SqliteCommand(sql, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        stats.BusCount = reader.IsDBNull(0) ? 0 : reader.GetInt32(0);
                        stats.DriverCount = reader.IsDBNull(1) ? 0 : reader.GetInt32(1);
                        stats.TotalTrips = reader.IsDBNull(2) ? 0 : reader.GetInt32(2);
                        stats.CompletedTrips = reader.IsDBNull(3) ? 0 : reader.GetInt32(3);
                        stats.MaintenanceCount = reader.IsDBNull(4) ? 0 : reader.GetInt32(4);
                        stats.ActiveUsers = reader.IsDBNull(5) ? 0 : reader.GetInt32(5);
                        stats.WaybillsCount = reader.IsDBNull(6) ? 0 : reader.GetInt32(6);
                        stats.TotalFuel = reader.IsDBNull(7) ? 0 : reader.GetDouble(7);
                        stats.TotalPassengers = reader.IsDBNull(8) ? 0 : reader.GetInt32(8);
                        stats.FuelCost = reader.IsDBNull(9) ? 0 : reader.GetDouble(9);
                        stats.RefillsCount = reader.IsDBNull(10) ? 0 : reader.GetInt32(10);
                    }
                }

                // Дополнительная статистика по водителям
                var sqlDrivers = "SELECT COUNT(*) FROM Drivers WHERE MedicalDate >= date('now')";
                using (var cmd = new SqliteCommand(sqlDrivers, conn))
                {
                    var result = cmd.ExecuteScalar();
                    stats.DriversWithValidMedical = result != null ? Convert.ToInt32(result) : 0;
                }

                // Дополнительная статистика по автобусам
                var sqlBuses = "SELECT SUM(Capacity) FROM Buses";
                using (var cmd = new SqliteCommand(sqlBuses, conn))
                {
                    var result = cmd.ExecuteScalar();
                    stats.TotalCapacity = result != null && result != DBNull.Value ? Convert.ToInt32(result) : 0;
                }
            }

            return stats;
        }

        private class GeneralStatistics
        {
            public int BusCount { get; set; }
            public int DriverCount { get; set; }
            public int TotalTrips { get; set; }
            public int CompletedTrips { get; set; }
            public int MaintenanceCount { get; set; }
            public int ActiveUsers { get; set; }
            public int WaybillsCount { get; set; }
            public double TotalFuel { get; set; }
            public int TotalPassengers { get; set; }
            public double FuelCost { get; set; }
            public int RefillsCount { get; set; }
            public int DriversWithValidMedical { get; set; }
            public int TotalCapacity { get; set; }
            public double TripCompletionRate => TotalTrips > 0 ? (CompletedTrips * 100.0 / TotalTrips) : 0;
        }

        private class GeneralStatsComponent : IComponent
        {
            private readonly GeneralStatistics _stats;

            public GeneralStatsComponent(GeneralStatistics stats)
            {
                _stats = stats;
            }

            public void Compose(IContainer container)
            {
                container.Column(column =>
                {
                    column.Spacing(15);

                    // Сводная статистика в виде карточек
                    column.Item().Grid(grid =>
                    {
                        grid.Columns(3);
                        grid.Spacing(10);

                        AddStatCard(grid, "АВТОБУСОВ", _stats.BusCount.ToString(), "ед.", Colors.Blue.Accent3);
                        AddStatCard(grid, "ВОДИТЕЛЕЙ", _stats.DriverCount.ToString(), "чел.", Colors.Green.Accent3);
                        AddStatCard(grid, "АКТИВНЫХ ПОЛЬЗОВАТЕЛЕЙ", _stats.ActiveUsers.ToString(), "", Colors.Purple.Accent3);
                        AddStatCard(grid, "ОБЩАЯ ВМЕСТИМОСТЬ", _stats.TotalCapacity.ToString(), "мест", Colors.Orange.Accent3);
                        AddStatCard(grid, "ГОДНЫХ ВОДИТЕЛЕЙ", _stats.DriversWithValidMedical.ToString(), $"из {_stats.DriverCount}", Colors.Teal.Accent3);
                        AddStatCard(grid, "ВЫПОЛНЕНО РЕЙСОВ", _stats.CompletedTrips.ToString(), $"из {_stats.TotalTrips}", Colors.LightGreen.Accent3);
                        AddStatCard(grid, "ЗАПРАВОК", _stats.RefillsCount.ToString(), "", Colors.Cyan.Accent3);
                        AddStatCard(grid, "ПУТЕВЫХ ЛИСТОВ", _stats.WaybillsCount.ToString(), "", Colors.DeepOrange.Accent3);
                        AddStatCard(grid, "ПАССАЖИРОВ ПЕРЕВЕЗЕНО", _stats.TotalPassengers.ToString(), "чел.", Colors.Pink.Accent3);
                    });

                    // Аналитическая справка
                    column.Item().Background(Colors.Grey.Lighten1).Padding(15).Column(col =>
                    {
                        col.Spacing(8);

                        col.Item().Text("АНАЛИТИЧЕСКАЯ СПРАВКА").Bold().FontSize(12);

                        var analysisText = "• Система управления автопарком функционирует стабильно\n" +
                                          $"• Парк состоит из {_stats.BusCount} автобусов общей вместимостью {_stats.TotalCapacity} мест\n" +
                                          $"• В штате {_stats.DriverCount} водителей, из них {_stats.DriversWithValidMedical} с действующим медосмотром\n" +
                                          $"• Выполнено {_stats.CompletedTrips} из {_stats.TotalTrips} запланированных рейсов ({_stats.TripCompletionRate:N1}%)\n" +
                                          $"• Оформлено {_stats.WaybillsCount} путевых листов\n" +
                                          $"• Перевезено {_stats.TotalPassengers} пассажиров\n" +
                                          $"• Расход топлива: {_stats.TotalFuel:N0} литров\n" +
                                          $"• Общая стоимость топлива: {_stats.FuelCost:N2} руб.\n" +
                                          $"• Проведено {_stats.MaintenanceCount} работ по техобслуживанию\n" +
                                          $"• Активных пользователей системы: {_stats.ActiveUsers} человек";

                        col.Item().Text(analysisText).FontSize(9);
                    });
                });
            }

            private void AddStatCard(GridDescriptor grid, string title, string value, string unit, Color color)
            {
                grid.Item().Background(Colors.Grey.Lighten1).Border(1).BorderColor(color).Padding(10).Column(col =>
                {
                    col.Item().Text(title).FontSize(8).SemiBold();

                    var text = value;
                    if (!string.IsNullOrEmpty(unit))
                        text += " " + unit;

                    col.Item().Text(text).Bold().FontSize(16).FontColor(color);
                });
            }
        }
    }
}