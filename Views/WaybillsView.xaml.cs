using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Avtobusy.Models;
using Avtobusy.Services;

namespace Avtobusy.Views
{
    public partial class WaybillsView : BasePage  // ИЗМЕНЕНО: наследуем от BasePage
    {
        private const string connectionString = "Data Source=Data/autobusy.db";
        private List<Waybill> _allWaybills = new List<Waybill>();

        public WaybillsView()
        {
            InitializeComponent();
            // LoadData() вызывается автоматически в BasePage_Loaded
        }

        // ИЗМЕНЕНО: Переименовываем метод в LoadData
        protected override void LoadData()
        {
            try
            {
                LoadFilters();
                LoadWaybills();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки путевых листов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadFilters()
        {
            // Загрузка водителей
            DriverFilter.Items.Clear();
            DriverFilter.Items.Add("Все водители");

            using var conn = new SqliteConnection(connectionString);
            conn.Open();

            using var cmd = new SqliteCommand("SELECT Id, Name FROM Drivers ORDER BY Name", conn);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                var id = reader.GetInt32(0);
                var name = reader.IsDBNull(1) ? "" : reader.GetString(1);
                DriverFilter.Items.Add(new ComboBoxItem { Content = name, Tag = id });
            }

            // Загрузка автобусов
            BusFilter.Items.Clear();
            BusFilter.Items.Add("Все автобусы");

            using var cmd2 = new SqliteCommand("SELECT Id, Number FROM Buses ORDER BY Number", conn);
            using var reader2 = cmd2.ExecuteReader();

            while (reader2.Read())
            {
                var id = reader2.GetInt32(0);
                var number = reader2.IsDBNull(1) ? "" : reader2.GetString(1);
                BusFilter.Items.Add(new ComboBoxItem { Content = number, Tag = id });
            }

            DriverFilter.SelectedIndex = 0;
            BusFilter.SelectedIndex = 0;
            StatusFilter.SelectedIndex = 0;
            DateFromFilter.SelectedDate = DateTime.Now.AddMonths(-1);
            DateToFilter.SelectedDate = DateTime.Now;
        }

        private void LoadWaybills()
        {
            _allWaybills.Clear();
            using var conn = new SqliteConnection(connectionString);
            conn.Open();

            string sql = @"
        SELECT 
            W.Id, 
            W.WaybillNumber, 
            W.RouteRequestId, 
            W.IssueDate, 
            W.DriverId, 
            W.BusId, 
            W.StartOdometer, 
            W.EndOdometer, 
            W.FuelConsumed, 
            W.PassengersCount, 
            W.Status, 
            W.DispatcherSignature, 
            W.DriverSignature, 
            W.CreatedAt,
            D.Name as DriverName, 
            D.LicenseNumber as DriverLicense,
            B.Number as BusNumber,
            B.Model as BusModel,
            RR.StartPoint, 
            RR.EndPoint, 
            RR.RouteId,
            RT.Name as RouteName,
            RT.StartPoint as RouteStart, 
            RT.EndPoint as RouteEnd,
            RT.DistanceKm as RouteDistance,
            RT.TariffId as RouteTariffId,
            T.Name as TariffName,
            T.PricePerKm as TariffPrice
        FROM Waybills W
        LEFT JOIN Drivers D ON W.DriverId = D.Id
        LEFT JOIN Buses B ON W.BusId = B.Id
        LEFT JOIN RouteRequests RR ON W.RouteRequestId = RR.Id
        LEFT JOIN Routes RT ON RR.RouteId = RT.Id
        LEFT JOIN Tariffs T ON RT.TariffId = T.Id
        ORDER BY W.IssueDate DESC
    ";

            using var cmd = new SqliteCommand(sql, conn);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                // Получаем тариф
                string tariffInfo = "";
                int tariffNameIndex = reader.GetOrdinal("TariffName");
                int tariffPriceIndex = reader.GetOrdinal("TariffPrice");

                if (!reader.IsDBNull(tariffNameIndex) && !reader.IsDBNull(tariffPriceIndex))
                {
                    var tariffName = reader.GetString(tariffNameIndex);
                    var tariffPrice = reader.GetDouble(tariffPriceIndex);
                    tariffInfo = $"{tariffName} - {tariffPrice} руб/км";
                }

                // Получаем информацию о маршруте
                string routeDisplay;
                int routeIdIndex = reader.GetOrdinal("RouteId");
                int routeNameIndex = reader.GetOrdinal("RouteName");
                int routeStartIndex = reader.GetOrdinal("RouteStart");
                int routeEndIndex = reader.GetOrdinal("RouteEnd");
                int startPointIndex = reader.GetOrdinal("StartPoint");
                int endPointIndex = reader.GetOrdinal("EndPoint");

                if (!reader.IsDBNull(routeIdIndex) && !reader.IsDBNull(routeNameIndex))
                {
                    var routeId = reader.GetInt32(routeIdIndex);
                    var routeName = reader.GetString(routeNameIndex);
                    var routeStart = reader.GetString(routeStartIndex);
                    var routeEnd = reader.GetString(routeEndIndex);
                    routeDisplay = $"{routeName} ({routeStart} → {routeEnd})";
                }
                else
                {
                    var startPoint = reader.GetString(startPointIndex);
                    var endPoint = reader.GetString(endPointIndex);
                    routeDisplay = $"{startPoint} → {endPoint}";
                }

                var waybill = new Waybill
                {
                    Id = reader.GetInt32(reader.GetOrdinal("Id")),
                    WaybillNumber = reader.GetString(reader.GetOrdinal("WaybillNumber")),
                    RouteRequestId = reader.GetInt32(reader.GetOrdinal("RouteRequestId")),
                    IssueDate = reader.GetString(reader.GetOrdinal("IssueDate")),
                    DriverId = reader.GetInt32(reader.GetOrdinal("DriverId")),
                    BusId = reader.GetInt32(reader.GetOrdinal("BusId")),
                    StartOdometer = reader.IsDBNull(reader.GetOrdinal("StartOdometer")) ? 0 : reader.GetDouble(reader.GetOrdinal("StartOdometer")),
                    EndOdometer = reader.IsDBNull(reader.GetOrdinal("EndOdometer")) ? 0 : reader.GetDouble(reader.GetOrdinal("EndOdometer")),
                    FuelConsumed = reader.IsDBNull(reader.GetOrdinal("FuelConsumed")) ? 0 : reader.GetDouble(reader.GetOrdinal("FuelConsumed")),
                    PassengersCount = reader.GetInt32(reader.GetOrdinal("PassengersCount")),
                    Status = reader.GetString(reader.GetOrdinal("Status")),
                    DispatcherSignature = reader.IsDBNull(reader.GetOrdinal("DispatcherSignature")) ? "" : reader.GetString(reader.GetOrdinal("DispatcherSignature")),
                    DriverSignature = reader.IsDBNull(reader.GetOrdinal("DriverSignature")) ? "" : reader.GetString(reader.GetOrdinal("DriverSignature")),
                    CreatedAt = reader.IsDBNull(reader.GetOrdinal("CreatedAt")) ? "" : reader.GetString(reader.GetOrdinal("CreatedAt")),
                    Driver = new Driver
                    {
                        Name = reader.GetString(reader.GetOrdinal("DriverName")),
                        LicenseNumber = reader.IsDBNull(reader.GetOrdinal("DriverLicense")) ? "" : reader.GetString(reader.GetOrdinal("DriverLicense"))
                    },
                    Bus = new Bus
                    {
                        Number = reader.GetString(reader.GetOrdinal("BusNumber")),
                        Model = reader.IsDBNull(reader.GetOrdinal("BusModel")) ? "" : reader.GetString(reader.GetOrdinal("BusModel"))
                    },
                    DisplayRouteInfo = routeDisplay,
                    TariffInfo = tariffInfo
                };

                // Загружаем остановки маршрута
                int routeIdIndex2 = reader.GetOrdinal("RouteId");
                if (!reader.IsDBNull(routeIdIndex2))
                {
                    var routeId = reader.GetInt32(routeIdIndex2);
                    waybill.RouteStopsInfo = LoadRouteStopsInfo(routeId);
                }

                _allWaybills.Add(waybill);
            }

            ApplyFilters();
        }

        private void ApplyFilters()
        {
            try
            {
                var filtered = _allWaybills.AsEnumerable();

                // Фильтр по дате
                if (DateFromFilter.SelectedDate.HasValue)
                {
                    var fromDate = DateFromFilter.SelectedDate.Value.Date;
                    filtered = filtered.Where(w =>
                        DateTime.TryParse(w.IssueDate, out var date) && date.Date >= fromDate);
                }

                if (DateToFilter.SelectedDate.HasValue)
                {
                    var toDate = DateToFilter.SelectedDate.Value.Date;
                    filtered = filtered.Where(w =>
                        DateTime.TryParse(w.IssueDate, out var date) && date.Date <= toDate);
                }

                // Фильтр по водителю
                if (DriverFilter.SelectedItem is ComboBoxItem driverItem && driverItem.Tag is int driverId)
                {
                    filtered = filtered.Where(w => w.DriverId == driverId);
                }

                // Фильтр по автобусу
                if (BusFilter.SelectedItem is ComboBoxItem busItem && busItem.Tag is int busId)
                {
                    filtered = filtered.Where(w => w.BusId == busId);
                }

                // Фильтр по статусу
                if (StatusFilter.SelectedItem is ComboBoxItem statusItem && statusItem.Content is string status && status != "Все")
                {
                    filtered = filtered.Where(w => w.Status == status);
                }

                WaybillsGrid.ItemsSource = filtered.ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка применения фильтров: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Filter_Changed(object sender, EventArgs e)
        {
            ApplyFilters();
        }

        private void CreateFromRoute_Click(object sender, RoutedEventArgs e)
        {
            var routeSelectionWindow = new WaybillRouteSelectionWindow();
            routeSelectionWindow.Owner = Application.Current.MainWindow;
            if (routeSelectionWindow.ShowDialog() == true && routeSelectionWindow.SelectedRouteRequest != null)
            {
                var generateWindow = new GenerateWaybillWindow(routeSelectionWindow.SelectedRouteRequest);
                generateWindow.Owner = Application.Current.MainWindow;
                if (generateWindow.ShowDialog() == true)
                {
                    LoadData();
                }
            }
        }

        private void ViewWaybill_Click(object sender, RoutedEventArgs e)
        {
            if (WaybillsGrid.SelectedItem is Waybill selected)
            {
                var viewWindow = new ViewWaybillWindow(selected);
                viewWindow.Owner = Application.Current.MainWindow;
                viewWindow.ShowDialog();
            }
            else
            {
                MessageBox.Show("Выберите путевой лист для просмотра.", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void EditWaybill_Click(object sender, RoutedEventArgs e)
        {
            if (WaybillsGrid.SelectedItem is Waybill selected)
            {
                // Загружаем полные данные путевого листа
                var fullWaybill = LoadFullWaybill(selected.Id);
                if (fullWaybill != null)
                {
                    var editWindow = new EditWaybillWindow(fullWaybill);
                    editWindow.Owner = Application.Current.MainWindow;
                    if (editWindow.ShowDialog() == true)
                    {
                        LoadData();
                    }
                }
            }
            else
            {
                MessageBox.Show("Выберите путевой лист для редактирования.", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private Waybill LoadFullWaybill(int waybillId)
        {
            using var conn = new SqliteConnection(connectionString);
            conn.Open();

            string sql = @"
        SELECT 
            W.Id, 
            W.WaybillNumber, 
            W.RouteRequestId, 
            W.IssueDate, 
            W.DriverId, 
            W.BusId, 
            W.StartOdometer, 
            W.EndOdometer, 
            W.FuelConsumed, 
            W.PassengersCount, 
            W.Status, 
            W.DispatcherSignature, 
            W.DriverSignature, 
            W.CreatedAt,
            D.Name as DriverName, 
            D.LicenseNumber,
            B.Number as BusNumber, 
            B.Model as BusModel,
            RR.StartPoint, 
            RR.EndPoint, 
            RR.StartDate as RouteStartDate, 
            RR.StartTime as RouteStartTime,
            RR.EndDate as RouteEndDate, 
            RR.EndTime as RouteEndTime, 
            RR.RouteId,
            RT.Name as RouteName, 
            RT.StartPoint as RouteStart, 
            RT.EndPoint as RouteEnd,
            RT.DistanceKm, 
            RT.TariffId,
            T.Name as TariffName, 
            T.PricePerKm as TariffPrice
        FROM Waybills W
        LEFT JOIN Drivers D ON W.DriverId = D.Id
        LEFT JOIN Buses B ON W.BusId = B.Id
        LEFT JOIN RouteRequests RR ON W.RouteRequestId = RR.Id
        LEFT JOIN Routes RT ON RR.RouteId = RT.Id
        LEFT JOIN Tariffs T ON RT.TariffId = T.Id
        WHERE W.Id = @id";

            using var cmd = new SqliteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", waybillId);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                var waybill = new Waybill
                {
                    Id = reader.GetInt32(reader.GetOrdinal("Id")),
                    WaybillNumber = reader.GetString(reader.GetOrdinal("WaybillNumber")),
                    RouteRequestId = reader.GetInt32(reader.GetOrdinal("RouteRequestId")),
                    IssueDate = reader.GetString(reader.GetOrdinal("IssueDate")),
                    DriverId = reader.GetInt32(reader.GetOrdinal("DriverId")),
                    BusId = reader.GetInt32(reader.GetOrdinal("BusId")),
                    StartOdometer = reader.IsDBNull(reader.GetOrdinal("StartOdometer")) ? 0 : reader.GetDouble(reader.GetOrdinal("StartOdometer")),
                    EndOdometer = reader.IsDBNull(reader.GetOrdinal("EndOdometer")) ? 0 : reader.GetDouble(reader.GetOrdinal("EndOdometer")),
                    FuelConsumed = reader.IsDBNull(reader.GetOrdinal("FuelConsumed")) ? 0 : reader.GetDouble(reader.GetOrdinal("FuelConsumed")),
                    PassengersCount = reader.GetInt32(reader.GetOrdinal("PassengersCount")),
                    Status = reader.GetString(reader.GetOrdinal("Status")),
                    DispatcherSignature = reader.IsDBNull(reader.GetOrdinal("DispatcherSignature")) ? "" : reader.GetString(reader.GetOrdinal("DispatcherSignature")),
                    DriverSignature = reader.IsDBNull(reader.GetOrdinal("DriverSignature")) ? "" : reader.GetString(reader.GetOrdinal("DriverSignature")),
                    CreatedAt = reader.IsDBNull(reader.GetOrdinal("CreatedAt")) ? "" : reader.GetString(reader.GetOrdinal("CreatedAt"))
                };

                // Водитель
                waybill.Driver = new Driver
                {
                    Name = reader.GetString(reader.GetOrdinal("DriverName")),
                    LicenseNumber = reader.GetString(reader.GetOrdinal("LicenseNumber"))
                };

                // Автобус
                waybill.Bus = new Bus
                {
                    Number = reader.GetString(reader.GetOrdinal("BusNumber")),
                    Model = reader.GetString(reader.GetOrdinal("BusModel"))
                };

                // Информация о рейсе
                string routeDisplay;
                int? routeId = reader.IsDBNull(reader.GetOrdinal("RouteId")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("RouteId"));

                if (routeId.HasValue)
                {
                    string routeName = reader.GetString(reader.GetOrdinal("RouteName"));
                    string routeStart = reader.GetString(reader.GetOrdinal("RouteStart"));
                    string routeEnd = reader.GetString(reader.GetOrdinal("RouteEnd"));

                    if (!string.IsNullOrWhiteSpace(routeName))
                    {
                        routeDisplay = $"{routeName} ({routeStart} → {routeEnd})";
                    }
                    else
                    {
                        routeDisplay = $"{routeStart} → {routeEnd}";
                    }

                    // Загружаем остановки маршрута
                    waybill.RouteStopsInfo = LoadRouteStopsInfo(routeId.Value);

                    // Загружаем тариф
                    if (!reader.IsDBNull(reader.GetOrdinal("TariffId")))
                    {
                        string tariffName = reader.GetString(reader.GetOrdinal("TariffName"));
                        double tariffPrice = reader.GetDouble(reader.GetOrdinal("TariffPrice"));
                        waybill.TariffInfo = $"{tariffName} - {tariffPrice} руб/км";
                    }
                }
                else
                {
                    // Если нет маршрута, используем данные из RouteRequest
                    string startPoint = reader.GetString(reader.GetOrdinal("StartPoint"));
                    string endPoint = reader.GetString(reader.GetOrdinal("EndPoint"));
                    routeDisplay = $"{startPoint} → {endPoint}";
                    waybill.RouteStopsInfo = "Остановки не указаны";
                    waybill.TariffInfo = "Тариф не указан";
                }

                waybill.DisplayRouteInfo = routeDisplay;

                return waybill;
            }

            MessageBox.Show("Путевой лист не найден", "Ошибка",
                           MessageBoxButton.OK, MessageBoxImage.Error);
            return null;
        }

        private void PrintWaybill_Click(object sender, RoutedEventArgs e)
        {
            if (WaybillsGrid.SelectedItem is Waybill selected)
            {
                MessageBox.Show($"Печать путевого листа {selected.WaybillNumber}", "Печать",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show("Выберите путевой лист для печати.", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void DeleteWaybill_Click(object sender, RoutedEventArgs e)
        {
            if (WaybillsGrid.SelectedItem is Waybill selected)
            {
                if (MessageBox.Show("Удалить выбранный путевой лист?", "Подтверждение",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    using var conn = new SqliteConnection(connectionString);
                    conn.Open();

                    using var cmd = new SqliteCommand("DELETE FROM Waybills WHERE Id = @id", conn);
                    cmd.Parameters.AddWithValue("@id", selected.Id);
                    cmd.ExecuteNonQuery();

                    LoadData();
                }
            }
            else
            {
                MessageBox.Show("Выберите путевой лист для удаления.", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            LoadData();
        }

        private string LoadRouteStopsInfo(int? routeId)
        {
            if (!routeId.HasValue) return "Маршрут не указан";

            try
            {
                using var conn = new SqliteConnection(connectionString);
                conn.Open();

                string sql = @"
            SELECT Name, DistanceFromStartKm 
            FROM RouteStops 
            WHERE RouteId = @routeId 
            ORDER BY Ordinal
        ";

                using var cmd = new SqliteCommand(sql, conn);
                cmd.Parameters.AddWithValue("@routeId", routeId.Value);

                using var reader = cmd.ExecuteReader();

                var stops = new System.Collections.Generic.List<string>();
                while (reader.Read())
                {
                    var name = reader.IsDBNull(0) ? "" : reader.GetString(0);
                    var distance = reader.IsDBNull(1) ? "" : $" ({reader.GetDouble(1)} км)";
                    stops.Add($"{name}{distance}");
                }

                return stops.Count > 0 ? string.Join(" → ", stops) : "Остановки не указаны";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка загрузки остановок: {ex.Message}");
                return $"Ошибка загрузки остановок: {ex.Message}";
            }
        }
    }
}
