using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using Avtobusy.Models;

namespace Avtobusy.Views
{
    public partial class ViewWaybillWindow : Window
    {
        private const string connectionString = "Data Source=Data/autobusy.db";
        private readonly Waybill _waybill;

        public ViewWaybillWindow(Waybill waybill)
        {
            InitializeComponent();
            _waybill = waybill;
            LoadWaybillDetails();
        }

        private void LoadWaybillDetails()
        {
            if (_waybill != null && _waybill.Id > 0)
            {
                var fullWaybill = LoadFullWaybill(_waybill.Id);
                if (fullWaybill != null)
                {
                    DisplayWaybillInfo(fullWaybill);
                }
            }
            else
            {
                MessageBox.Show("Путевой лист не загружен", "Ошибка",
                               MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
            }
        }

        private void DisplayWaybillInfo(Waybill waybill)
        {
            try
            {
                // Заголовок окна и главный заголовок
                TitleText.Text = $"Путевой лист № {waybill.WaybillNumber}";

                // Основная информация
                WaybillNumberText.Text = $"Номер: {waybill.WaybillNumber}";
                IssueDateText.Text = $"Дата выдачи: {FormatDate(waybill.IssueDate)}";
                StatusText.Text = $"Статус: {waybill.Status}";

                // Рейс и транспорт
                // Разделяем информацию о маршруте и времени
                string routeDisplay = waybill.DisplayRouteInfo ?? "";
                string timeInfo = "";

                if (routeDisplay.Contains("| Время:"))
                {
                    int timeIndex = routeDisplay.IndexOf("| Время:");
                    if (timeIndex > 0)
                    {
                        timeInfo = routeDisplay.Substring(timeIndex + 9); // "+ 9" чтобы пропустить "| Время: "
                        routeDisplay = routeDisplay.Substring(0, timeIndex).Trim();
                    }
                }

                RouteText.Text = $"Маршрут: {routeDisplay}";

                // Если есть время, добавляем отдельно
                if (!string.IsNullOrEmpty(timeInfo))
                {
                    RouteText.Text += $"\nВремя рейса: {timeInfo}";
                }

                // Автобус
                if (waybill.Bus != null && !string.IsNullOrEmpty(waybill.Bus.Number))
                {
                    BusText.Text = $"Автобус: {waybill.Bus.Number}" +
                                   (string.IsNullOrEmpty(waybill.Bus.Model) ? "" : $" ({waybill.Bus.Model})");
                }
                else
                {
                    BusText.Text = "Автобус: не указан";
                }

                // Водитель
                if (waybill.Driver != null && !string.IsNullOrEmpty(waybill.Driver.Name))
                {
                    string driverInfo = $"Водитель: {waybill.Driver.Name}";
                    if (!string.IsNullOrEmpty(waybill.Driver.LicenseNumber))
                    {
                        driverInfo += $" (В/У: {waybill.Driver.LicenseNumber})";
                    }
                    DriverText.Text = driverInfo;
                }
                else
                {
                    DriverText.Text = "Водитель: не указан";
                }

                // Остановки маршрута
                if (!string.IsNullOrEmpty(waybill.RouteStopsInfo) &&
                    waybill.RouteStopsInfo != "Остановки не указаны")
                {
                    RouteStopsText.Text = waybill.RouteStopsInfo.Replace(" – ", " → ");
                }
                else
                {
                    RouteStopsText.Text = "Остановки не указаны";
                }

                // Тариф маршрута
                if (!string.IsNullOrEmpty(waybill.TariffInfo) &&
                    !waybill.TariffInfo.Contains("Тариф не указан"))
                {
                    TariffInfoText.Text = $"Тариф: {waybill.TariffInfo}";
                }
                else
                {
                    TariffInfoText.Text = "Тариф: не указан";
                }

                // Показания и пробег
                OdometerText.Text = $"Показания одометра: {waybill.StartOdometer:N0} км → {waybill.EndOdometer:N0} км";

                var distance = waybill.EndOdometer - waybill.StartOdometer;
                DistanceText.Text = $"Пройдено расстояние: {distance:N1} км";

                FuelText.Text = $"Топливо израсходовано: {waybill.FuelConsumed} л";
                PassengersText.Text = $"Пассажиров перевезено: {waybill.PassengersCount}";

                // Подписи
                if (!string.IsNullOrEmpty(waybill.DispatcherSignature))
                {
                    DispatcherSignatureText.Text = $"Подпись диспетчера: {waybill.DispatcherSignature}";
                }
                else
                {
                    DispatcherSignatureText.Text = "Подпись диспетчера: отсутствует";
                }

                if (!string.IsNullOrEmpty(waybill.DriverSignature))
                {
                    DriverSignatureText.Text = $"Подпись водителя: {waybill.DriverSignature}";
                }
                else
                {
                    DriverSignatureText.Text = "Подпись водителя: отсутствует";
                }

                // Дополнительная информация
                if (!string.IsNullOrEmpty(waybill.CreatedAt))
                {
                    CreatedAtText.Text = $"Дата создания записи: {FormatDateTime(waybill.CreatedAt)}";
                }
                else
                {
                    CreatedAtText.Text = "Дата создания: не указана";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при отображении информации: {ex.Message}", "Ошибка",
                               MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private string FormatRouteDisplay(string routeDisplay)
        {
            if (string.IsNullOrEmpty(routeDisplay))
                return "Маршрут не указан";

            // Исправляем некорректное отображение "12:33 (1 → Маршрут 1)"
            if (routeDisplay.Contains("12:33") && routeDisplay.Contains("→ Маршрут"))
            {
                // Извлекаем нормальное название маршрута
                int arrowIndex = routeDisplay.IndexOf("→");
                if (arrowIndex > 0)
                {
                    var routeName = routeDisplay.Substring(arrowIndex + 2).Trim();
                    if (routeName.Contains("Маршрут"))
                    {
                        return routeName;
                    }
                }
            }

            return routeDisplay;
        }

        private Waybill LoadFullWaybill(int waybillId)
        {
            using var conn = new SqliteConnection(connectionString);
            conn.Open();

            string sql = @"
        SELECT 
            W.Id, W.WaybillNumber, W.RouteRequestId, W.IssueDate, 
            W.DriverId, W.BusId, W.StartOdometer, W.EndOdometer, 
            W.FuelConsumed, W.PassengersCount, W.Status, 
            W.DispatcherSignature, W.DriverSignature, W.CreatedAt,
            
            -- Водитель
            D.Name as DriverName, D.LicenseNumber as DriverLicense,
            
            -- Автобус
            B.Number as BusNumber, B.Model as BusModel,
            
            -- Рейс (RouteRequest) - ЭТО ГЛАВНАЯ ПРОБЛЕМА
            RR.StartPoint as RequestStartPoint, 
            RR.EndPoint as RequestEndPoint, 
            RR.StartDate, 
            RR.StartTime, 
            RR.EndDate, 
            RR.EndTime,
            RR.RouteId as RequestRouteId,
            
            -- Маршрут (если есть)
            RT.Id as RouteId,
            RT.Name as RouteName, 
            RT.StartPoint as RouteStartPoint, 
            RT.EndPoint as RouteEndPoint,
            RT.DistanceKm,
            RT.TariffId
            
        FROM Waybills W
        INNER JOIN Drivers D ON W.DriverId = D.Id
        INNER JOIN Buses B ON W.BusId = B.Id
        INNER JOIN RouteRequests RR ON W.RouteRequestId = RR.Id
        LEFT JOIN Routes RT ON RR.RouteId = RT.Id
        WHERE W.Id = @id";

            using var cmd = new SqliteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", waybillId);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                var waybill = new Waybill
                {
                    Id = reader.GetInt32(0),
                    WaybillNumber = reader.IsDBNull(1) ? "" : reader.GetString(1),
                    RouteRequestId = reader.GetInt32(2),
                    IssueDate = reader.IsDBNull(3) ? "" : reader.GetString(3),
                    DriverId = reader.GetInt32(4),
                    BusId = reader.GetInt32(5),
                    StartOdometer = reader.IsDBNull(6) ? 0 : reader.GetDouble(6),
                    EndOdometer = reader.IsDBNull(7) ? 0 : reader.GetDouble(7),
                    FuelConsumed = reader.IsDBNull(8) ? 0 : reader.GetDouble(8),
                    PassengersCount = reader.GetInt32(9),
                    Status = reader.IsDBNull(10) ? "" : reader.GetString(10),
                    DispatcherSignature = reader.IsDBNull(11) ? "" : reader.GetString(11),
                    DriverSignature = reader.IsDBNull(12) ? "" : reader.GetString(12),
                    CreatedAt = reader.IsDBNull(13) ? "" : reader.GetString(13)
                };

                // Водитель
                waybill.Driver = new Driver
                {
                    Id = waybill.DriverId,
                    Name = reader.IsDBNull(14) ? "" : reader.GetString(14),
                    LicenseNumber = reader.IsDBNull(15) ? "" : reader.GetString(15)
                };

                // Автобус
                waybill.Bus = new Bus
                {
                    Id = waybill.BusId,
                    Number = reader.IsDBNull(16) ? "" : reader.GetString(16),
                    Model = reader.IsDBNull(17) ? "" : reader.GetString(17)
                };

                // Основная проблема - получаем данные из RouteRequest
                string requestStartPoint = reader.IsDBNull(18) ? "" : reader.GetString(18);
                string requestEndPoint = reader.IsDBNull(19) ? "" : reader.GetString(19);
                string startDate = reader.IsDBNull(20) ? "" : reader.GetString(20);
                string startTime = reader.IsDBNull(21) ? "" : reader.GetString(21);
                string endDate = reader.IsDBNull(22) ? "" : reader.GetString(22);
                string endTime = reader.IsDBNull(23) ? "" : reader.GetString(23);
                int? requestRouteId = reader.IsDBNull(24) ? (int?)null : reader.GetInt32(24);

                // Формируем информацию о маршруте
                string routeDisplay = "";
                string routeTimeInfo = "";
                string routeStopsInfo = "";
                string tariffInfo = "";

                // Если есть RouteId, получаем данные из Routes
                if (requestRouteId.HasValue)
                {
                    int routeId = requestRouteId.Value;

                    // Загружаем маршрут
                    var route = LoadRoute(routeId);
                    if (route != null)
                    {
                        if (!string.IsNullOrWhiteSpace(route.Name))
                        {
                            routeDisplay = $"{route.Name} ({route.StartPoint} – {route.EndPoint})";
                        }
                        else
                        {
                            routeDisplay = $"{route.StartPoint} – {route.EndPoint}";
                        }

                        // Загружаем остановки
                        routeStopsInfo = LoadRouteStopsInfo(routeId);

                        // Загружаем тариф
                        var tariff = LoadTariff(route.TariffId ?? 0);
                        if (tariff != null && !string.IsNullOrEmpty(tariff.Name))
                        {
                            tariffInfo = $"{tariff.Name} - {tariff.PricePerKm} руб/км";
                        }
                    }
                }
                else
                {
                    // Если нет маршрута, используем данные из RouteRequest
                    routeDisplay = $"{requestStartPoint} – {requestEndPoint}";
                    routeStopsInfo = $"{requestStartPoint} → {requestEndPoint}";
                }

                // Формируем информацию о времени
                if (!string.IsNullOrEmpty(startDate) && !string.IsNullOrEmpty(startTime) &&
                    !string.IsNullOrEmpty(endDate) && !string.IsNullOrEmpty(endTime))
                {
                    routeTimeInfo = $"{startDate} {startTime} - {endDate} {endTime}";
                }

                // Сохраняем данные
                waybill.DisplayRouteInfo = routeDisplay;
                waybill.RouteStopsInfo = routeStopsInfo;
                waybill.TariffInfo = tariffInfo;

                // Добавляем дополнительную информацию о времени рейса
                if (!string.IsNullOrEmpty(routeTimeInfo))
                {
                    waybill.DisplayRouteInfo += $" | Время: {routeTimeInfo}";
                }

                return waybill;
            }

            MessageBox.Show("Путевой лист не найден", "Ошибка",
                           MessageBoxButton.OK, MessageBoxImage.Error);
            return null;
        }

        // Новые методы для загрузки данных
        private Route LoadRoute(int routeId)
        {
            try
            {
                using var conn = new SqliteConnection(connectionString);
                conn.Open();

                string sql = @"
            SELECT Id, Name, StartPoint, EndPoint, DistanceKm, TariffId
            FROM Routes 
            WHERE Id = @routeId";

                using var cmd = new SqliteCommand(sql, conn);
                cmd.Parameters.AddWithValue("@routeId", routeId);

                using var reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    return new Route
                    {
                        Id = reader.GetInt32(0),
                        Name = reader.IsDBNull(1) ? "" : reader.GetString(1),
                        StartPoint = reader.IsDBNull(2) ? "" : reader.GetString(2),
                        EndPoint = reader.IsDBNull(3) ? "" : reader.GetString(3),
                        DistanceKm = reader.IsDBNull(4) ? 0 : reader.GetDouble(4),
                        TariffId = reader.IsDBNull(5) ? (int?)null : reader.GetInt32(5)
                    };
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка загрузки маршрута: {ex.Message}");
            }

            return null;
        }

        private Tariff LoadTariff(int tariffId)
        {
            try
            {
                using var conn = new SqliteConnection(connectionString);
                conn.Open();

                string sql = @"
            SELECT Id, Name, PricePerKm
            FROM Tariffs 
            WHERE Id = @tariffId";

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

            return null;
        }

        private string LoadRouteStopsForWaybill(int waybillId)
        {
            try
            {
                using var conn = new SqliteConnection(connectionString);
                conn.Open();

                // Получаем RouteId через Waybill и RouteRequest
                string sql = @"
                    SELECT RT.Id 
                    FROM Waybills W
                    JOIN RouteRequests RR ON W.RouteRequestId = RR.Id
                    LEFT JOIN Routes RT ON RR.RouteId = RT.Id
                    WHERE W.Id = @waybillId";

                using var cmd = new SqliteCommand(sql, conn);
                cmd.Parameters.AddWithValue("@waybillId", waybillId);

                var routeIdObj = cmd.ExecuteScalar();
                if (routeIdObj != null && routeIdObj != DBNull.Value)
                {
                    int routeId = Convert.ToInt32(routeIdObj);
                    return LoadRouteStopsInfo(routeId);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка загрузки остановок для путевого листа: {ex.Message}");
            }

            return "Остановки не указаны";
        }

        private string LoadTariffForWaybill(int waybillId)
        {
            try
            {
                using var conn = new SqliteConnection(connectionString);
                conn.Open();

                // Получаем тариф через Waybill, RouteRequest, Route
                string sql = @"
                    SELECT T.Name, T.PricePerKm
                    FROM Waybills W
                    JOIN RouteRequests RR ON W.RouteRequestId = RR.Id
                    LEFT JOIN Routes RT ON RR.RouteId = RT.Id
                    LEFT JOIN Tariffs T ON RT.TariffId = T.Id
                    WHERE W.Id = @waybillId";

                using var cmd = new SqliteCommand(sql, conn);
                cmd.Parameters.AddWithValue("@waybillId", waybillId);

                using var reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    if (!reader.IsDBNull(0) && !reader.IsDBNull(1))
                    {
                        string tariffName = reader.GetString(0);
                        double tariffPrice = reader.GetDouble(1);
                        return $"{tariffName} - {tariffPrice} руб/км";
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка загрузки тарифа: {ex.Message}");
            }

            return "";
        }

        private string FormatDateTimeForDisplay(string dateTimeString)
        {
            if (DateTime.TryParse(dateTimeString, out var dateTime))
            {
                return dateTime.ToString("HH:mm");
            }
            return dateTimeString;
        }

        private string FormatDate(string dateString)
        {
            if (DateTime.TryParse(dateString, out var date))
            {
                return date.ToString("dd.MM.yyyy");
            }
            return dateString;
        }

        private string FormatDateTime(string dateTimeString)
        {
            if (DateTime.TryParse(dateTimeString, out var dateTime))
            {
                return dateTime.ToString("dd.MM.yyyy HH:mm");
            }
            return dateTimeString;
        }

        private string LoadRouteStopsInfo(int routeId)
        {
            try
            {
                using var conn = new SqliteConnection(connectionString);
                conn.Open();

                string sql = @"
                    SELECT Name 
                    FROM RouteStops 
                    WHERE RouteId = @routeId 
                    ORDER BY Ordinal";

                using var cmd = new SqliteCommand(sql, conn);
                cmd.Parameters.AddWithValue("@routeId", routeId);

                using var reader = cmd.ExecuteReader();

                var stops = new List<string>();
                while (reader.Read())
                {
                    var name = reader.IsDBNull(0) ? "" : reader.GetString(0);
                    if (!string.IsNullOrEmpty(name))
                        stops.Add(name);
                }

                return stops.Count > 0 ? string.Join(" → ", stops) : "Остановки не указаны";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка загрузки остановок: {ex.Message}");
                return $"Ошибка загрузки остановок: {ex.Message}";
            }
        }

        private void Print_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show($"Печать путевого листа {_waybill.WaybillNumber}", "Печать",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}