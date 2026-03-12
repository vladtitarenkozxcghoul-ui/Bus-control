using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Avtobusy.Models;

namespace Avtobusy.Views
{
    public partial class GenerateWaybillWindow : Window
    {
        private const string connectionString = "Data Source=Data/autobusy.db";
        private readonly RouteRequest _routeRequest;
        private Bus _bus;
        private Driver _driver;
        private Route _route;
        private List<RouteStop> _routeStops;
        private Tariff _tariff;

        public GenerateWaybillWindow(RouteRequest routeRequest)
        {
            InitializeComponent();
            _routeRequest = routeRequest;

            // Загружаем все необходимые данные
            LoadRouteData();
            InitializeFields();
            UpdatePreview();
        }

        private void LoadRouteData()
        {
            try
            {
                using var conn = new SqliteConnection(connectionString);
                conn.Open();

                // 1. Загружаем информацию о рейсе
                string sqlRouteRequest = @"
                    SELECT RR.*, 
                           D.Name as DriverName, D.LicenseNumber,
                           B.Number as BusNumber, B.Model as BusModel, B.Mileage,
                           RT.Id as RouteId, RT.Name as RouteName, RT.StartPoint, RT.EndPoint, 
                           RT.DistanceKm, RT.TariffId
                    FROM RouteRequests RR
                    LEFT JOIN Drivers D ON RR.DriverId = D.Id
                    LEFT JOIN Buses B ON RR.BusId = B.Id
                    LEFT JOIN Routes RT ON RR.RouteId = RT.Id
                    WHERE RR.Id = @id";

                using var cmd = new SqliteCommand(sqlRouteRequest, conn);
                cmd.Parameters.AddWithValue("@id", _routeRequest.Id);

                using var reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    // Загружаем базовую информацию о рейсе
                    _bus = new Bus
                    {
                        Id = reader.GetInt32(reader.GetOrdinal("BusId")),
                        Number = reader.IsDBNull(reader.GetOrdinal("BusNumber")) ? "" : reader.GetString(reader.GetOrdinal("BusNumber")),
                        Model = reader.IsDBNull(reader.GetOrdinal("BusModel")) ? "" : reader.GetString(reader.GetOrdinal("BusModel")),
                        Mileage = reader.IsDBNull(reader.GetOrdinal("Mileage")) ? 0 : reader.GetDouble(reader.GetOrdinal("Mileage"))
                    };

                    _driver = new Driver
                    {
                        Id = reader.GetInt32(reader.GetOrdinal("DriverId")),
                        Name = reader.IsDBNull(reader.GetOrdinal("DriverName")) ? "" : reader.GetString(reader.GetOrdinal("DriverName")),
                        LicenseNumber = reader.IsDBNull(reader.GetOrdinal("LicenseNumber")) ? "" : reader.GetString(reader.GetOrdinal("LicenseNumber"))
                    };

                    int? routeId = reader.IsDBNull(reader.GetOrdinal("RouteId")) ? null : reader.GetInt32(reader.GetOrdinal("RouteId"));

                    if (routeId.HasValue)
                    {
                        // Загружаем информацию о маршруте
                        _route = new Route
                        {
                            Id = routeId.Value,
                            Name = reader.IsDBNull(reader.GetOrdinal("RouteName")) ? "" : reader.GetString(reader.GetOrdinal("RouteName")),
                            StartPoint = reader.IsDBNull(reader.GetOrdinal("StartPoint")) ? "" : reader.GetString(reader.GetOrdinal("StartPoint")),
                            EndPoint = reader.IsDBNull(reader.GetOrdinal("EndPoint")) ? "" : reader.GetString(reader.GetOrdinal("EndPoint")),
                            DistanceKm = reader.IsDBNull(reader.GetOrdinal("DistanceKm")) ? 0 : reader.GetDouble(reader.GetOrdinal("DistanceKm"))
                        };

                        // Загружаем остановки маршрута
                        _routeStops = LoadRouteStops(routeId.Value);

                        // Загружаем тариф маршрута
                        int? tariffId = reader.IsDBNull(reader.GetOrdinal("TariffId")) ? null : reader.GetInt32(reader.GetOrdinal("TariffId"));
                        if (tariffId.HasValue)
                        {
                            _tariff = LoadTariff(tariffId.Value);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private List<RouteStop> LoadRouteStops(int routeId)
        {
            var stops = new List<RouteStop>();

            try
            {
                using var conn = new SqliteConnection(connectionString);
                conn.Open();

                string sql = @"
                    SELECT Id, RouteId, Ordinal, Name, DistanceFromStartKm 
                    FROM RouteStops 
                    WHERE RouteId = @routeId 
                    ORDER BY Ordinal";

                using var cmd = new SqliteCommand(sql, conn);
                cmd.Parameters.AddWithValue("@routeId", routeId);

                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    stops.Add(new RouteStop
                    {
                        Id = reader.GetInt32(0),
                        RouteId = reader.GetInt32(1),
                        Ordinal = reader.GetInt32(2),
                        Name = reader.IsDBNull(3) ? "" : reader.GetString(3),
                        DistanceFromStartKm = reader.IsDBNull(4) ? (double?)null : reader.GetDouble(4)
                    });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка загрузки остановок: {ex.Message}");
            }

            return stops;
        }

        private Tariff LoadTariff(int tariffId)
        {
            try
            {
                using var conn = new SqliteConnection(connectionString);
                conn.Open();

                string sql = "SELECT Id, Name, PricePerKm FROM Tariffs WHERE Id = @tariffId";

                using var cmd = new SqliteCommand(sql, conn);
                cmd.Parameters.AddWithValue("@tariffId", tariffId);

                using var reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    return new Tariff
                    {
                        Id = reader.GetInt32(0),
                        Name = reader.IsDBNull(1) ? "" : reader.GetString(1),
                        PricePerKm = reader.IsDBNull(2) ? 0 : reader.GetDouble(2)
                    };
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка загрузки тарифа: {ex.Message}");
            }

            return new Tariff();
        }

        private void InitializeFields()
        {
            // Заполняем информацию о рейсе
            RouteInfoText.Text = $"Маршрут: {GetRouteDisplay()}";
            DateTimeInfoText.Text = $"Время: {_routeRequest.StartDate} {_routeRequest.StartTime} - {_routeRequest.EndDate} {_routeRequest.EndTime}";
            BusDriverInfoText.Text = $"Автобус: {_bus?.Number} | Водитель: {_driver?.Name}";

            // Остановки маршрута
            if (_routeStops != null && _routeStops.Count > 0)
            {
                RouteStopsText.Text = string.Join(" → ", _routeStops.Select(s => s.Name));
            }
            else if (_route != null)
            {
                RouteStopsText.Text = $"{_route.StartPoint} → {_route.EndPoint}";
            }

            // Тариф маршрута
            if (_tariff != null)
            {
                TariffInfoText.Text = $"Тариф: {_tariff.Name} - {_tariff.PricePerKm} руб/км";
            }
            else
            {
                TariffInfoText.Text = "Тариф: Не указан";
            }

            // Автогенерация уникального номера путевого листа
            WaybillNumberBox.Text = GenerateUniqueWaybillNumber();

            // Пробег
            StartOdometerBox.Text = _bus?.Mileage.ToString() ?? "0";
            if (_route != null && _bus != null)
            {
                var estimatedEndOdometer = _bus.Mileage + _route.DistanceKm;
                EndOdometerBox.Text = estimatedEndOdometer.ToString();
            }

            IssueDatePicker.SelectedDate = DateTime.Now;
            DriverSignatureBox.Text = _driver?.Name ?? "";
            DispatcherSignatureBox.Text = "Диспетчер";
        }

        // Новый метод для генерации уникального номера
        private string GenerateUniqueWaybillNumber()
        {
            try
            {
                using var conn = new SqliteConnection(connectionString);
                conn.Open();

                // Базовый номер
                string baseNumber = $"АБ-{DateTime.Now:yyyyMMdd}-";

                // Проверяем, сколько уже существует номеров с таким префиксом сегодня
                using var cmd = new SqliteCommand(
                    "SELECT COUNT(*) FROM Waybills WHERE WaybillNumber LIKE @pattern", conn);
                cmd.Parameters.AddWithValue("@pattern", $"{baseNumber}%");

                int existingCount = Convert.ToInt32(cmd.ExecuteScalar());

                // Генерируем уникальный номер
                return $"{baseNumber}{existingCount + 1}";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка генерации номера: {ex.Message}");
                // Резервный вариант, если произошла ошибка
                return $"АБ-{DateTime.Now:yyyyMMdd-HHmmss}-{_routeRequest.Id}";
            }
        }

        private string GetRouteDisplay()
        {
            if (_route != null)
            {
                if (!string.IsNullOrWhiteSpace(_route.Name))
                {
                    return $"{_route.Name} ({_route.StartPoint} → {_route.EndPoint})";
                }
                return $"{_route.StartPoint} → {_route.EndPoint}";
            }

            // Если маршрут не загружен, используем данные из RouteRequest
            return $"{_routeRequest.StartPoint} → {_routeRequest.EndPoint}";
        }

        private void CalculateDistance(object sender, TextChangedEventArgs e)
        {
            if (double.TryParse(StartOdometerBox.Text, out double start) &&
                double.TryParse(EndOdometerBox.Text, out double end) &&
                end >= start)
            {
                var distance = end - start;
                TotalDistanceText.Text = $"{distance:N1} км";
            }
            else
            {
                TotalDistanceText.Text = "0 км";
            }

            UpdatePreview();
        }

        private void UpdatePreview()
        {
            string stopsInfo;
            if (_routeStops != null && _routeStops.Count > 0)
            {
                stopsInfo = string.Join(" → ", _routeStops.Select(s => s.Name));
            }
            else if (_route != null)
            {
                stopsInfo = $"{_route.StartPoint} → {_route.EndPoint}";
            }
            else
            {
                stopsInfo = $"{_routeRequest.StartPoint} → {_routeRequest.EndPoint}";
            }

            string tariffInfo;
            if (_tariff != null)
            {
                tariffInfo = $"{_tariff.Name} - {_tariff.PricePerKm} руб/км";
            }
            else
            {
                tariffInfo = "Не указан";
            }

            var preview = $@"ПУТЕВОЙ ЛИСТ № {WaybillNumberBox.Text}

Дата выдачи: {IssueDatePicker.SelectedDate:dd.MM.yyyy}
Маршрут: {GetRouteDisplay()}
Остановки: {stopsInfo}
Тариф: {tariffInfo}

Автобус: {_bus?.Number} ({_bus?.Model})
Водитель: {_driver?.Name} (В/У: {_driver?.LicenseNumber})

Показания одометра:
- При выезде: {StartOdometerBox.Text} км
- При возврате: {EndOdometerBox.Text} км
- Пройдено: {TotalDistanceText.Text}

Топливо израсходовано: {FuelConsumedBox.Text} л
Пассажиров перевезено: {PassengersCountBox.Text}

Подпись диспетчера: _________________ ({DispatcherSignatureBox.Text})
Подпись водителя: _________________ ({DriverSignatureBox.Text})

Дополнительные отметки:
{AdditionalNotesBox.Text}";

            PreviewText.Text = preview;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateInput()) return;

            try
            {
                using var conn = new SqliteConnection(connectionString);
                conn.Open();

                // Сохраняем путевой лист
                using var cmd = new SqliteCommand(
                    @"INSERT INTO Waybills (WaybillNumber, RouteRequestId, IssueDate, DriverId, BusId, 
                      StartOdometer, EndOdometer, TotalDistance, FuelConsumed, PassengersCount,
                      Status, DispatcherSignature, DriverSignature, CreatedAt)
                      VALUES (@number, @requestId, @issueDate, @driverId, @busId, 
                      @startOdo, @endOdo, @totalDist, @fuel, @passengers,
                      @status, @dispSig, @driverSig, @createdAt)", conn);

                double startOdo = double.Parse(StartOdometerBox.Text);
                double endOdo = double.Parse(EndOdometerBox.Text);
                double totalDist = endOdo - startOdo;

                cmd.Parameters.AddWithValue("@number", WaybillNumberBox.Text.Trim());
                cmd.Parameters.AddWithValue("@requestId", _routeRequest.Id);
                cmd.Parameters.AddWithValue("@issueDate", IssueDatePicker.SelectedDate.Value.ToString("yyyy-MM-dd"));
                cmd.Parameters.AddWithValue("@driverId", _driver.Id);
                cmd.Parameters.AddWithValue("@busId", _bus.Id);
                cmd.Parameters.AddWithValue("@startOdo", startOdo);
                cmd.Parameters.AddWithValue("@endOdo", endOdo);
                cmd.Parameters.AddWithValue("@totalDist", totalDist);
                cmd.Parameters.AddWithValue("@fuel", string.IsNullOrEmpty(FuelConsumedBox.Text) ? 0 : double.Parse(FuelConsumedBox.Text));
                cmd.Parameters.AddWithValue("@passengers", int.Parse(PassengersCountBox.Text));
                cmd.Parameters.AddWithValue("@status", "Создан");
                cmd.Parameters.AddWithValue("@dispSig", DispatcherSignatureBox.Text.Trim());
                cmd.Parameters.AddWithValue("@driverSig", DriverSignatureBox.Text.Trim());
                cmd.Parameters.AddWithValue("@createdAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

                cmd.ExecuteNonQuery();

                MessageBox.Show("Путевой лист успешно создан!", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool ValidateInput()
        {
            if (string.IsNullOrWhiteSpace(WaybillNumberBox.Text))
            {
                MessageBox.Show("Введите номер путевого листа.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            // Проверка на уникальность номера
            if (!IsWaybillNumberUnique(WaybillNumberBox.Text.Trim()))
            {
                MessageBox.Show("Путевой лист с таким номером уже существует. Пожалуйста, измените номер.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                WaybillNumberBox.Focus();
                WaybillNumberBox.SelectAll();
                return false;
            }

            if (!double.TryParse(StartOdometerBox.Text, out double start) || start < 0)
            {
                MessageBox.Show("Введите корректные показания одометра при выезде.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (!double.TryParse(EndOdometerBox.Text, out double end) || end < start)
            {
                MessageBox.Show("Показания одометра при возврате должны быть больше или равны показаниям при выезде.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (!string.IsNullOrEmpty(FuelConsumedBox.Text))
            {
                if (!double.TryParse(FuelConsumedBox.Text, out double fuel) || fuel < 0)
                {
                    MessageBox.Show("Введите корректное количество израсходованного топлива.", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }
            }

            if (!int.TryParse(PassengersCountBox.Text, out int passengers) || passengers < 0)
            {
                MessageBox.Show("Введите корректное количество пассажиров.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            return true;
        }

        private void Print_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Функция печати в разработке", "Информация",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void TextBox_TextChanged(object sender, TextChangedEventArgs e) => UpdatePreview();
        private void DatePicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e) => UpdatePreview();
        private bool IsWaybillNumberUnique(string waybillNumber)
        {
            try
            {
                using var conn = new SqliteConnection(connectionString);
                conn.Open();

                using var cmd = new SqliteCommand(
                    "SELECT COUNT(*) FROM Waybills WHERE WaybillNumber = @number", conn);
                cmd.Parameters.AddWithValue("@number", waybillNumber);

                int count = Convert.ToInt32(cmd.ExecuteScalar());
                return count == 0;
            }
            catch
            {
                return false;
            }
        }
    }
}