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
    public partial class RequestsView : BasePage  // ИЗМЕНЕНО: наследуем от BasePage
    {
        private const string connectionString = "Data Source=Data/autobusy.db";
        private List<RouteRequest> _allRequests = new List<RouteRequest>();

        public RequestsView()
        {
            InitializeComponent();

            FilterStartDate.SelectedDateChanged += (s, e) => ApplyFilters();
            FilterEndDate.SelectedDateChanged += (s, e) => ApplyFilters();
            FilterOnlyFuture.Checked += (s, e) => ApplyFilters();
            FilterOnlyFuture.Unchecked += (s, e) => ApplyFilters();
            FilterBus.SelectionChanged += (s, e) => ApplyFilters();
            FilterDriver.SelectionChanged += (s, e) => ApplyFilters();
            FilterText.TextChanged += (s, e) => ApplyFilters();
            FilterStartPoint.TextChanged += (s, e) => ApplyFilters();
            FilterEndPoint.TextChanged += (s, e) => ApplyFilters();

            // LoadData() вызывается автоматически в BasePage_Loaded
        }

        // ИЗМЕНЕНО: Переименовываем метод в LoadData
        protected override void LoadData()
        {
            try
            {
                LoadFilterLookups();
                LoadRequests();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки рейсов: {ex.Message}");
            }
        }

        private void LoadFilterLookups()
        {
            FilterBus.Items.Clear();
            FilterBus.Items.Add("(все)");
            FilterDriver.Items.Clear();
            FilterDriver.Items.Add("(все)");

            using var conn = new SqliteConnection(connectionString);
            conn.Open();

            using (var cmd = new SqliteCommand("SELECT Id, Number FROM Buses ORDER BY Number", conn))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    var id = r.GetInt32(0);
                    var num = r.IsDBNull(1) ? "" : r.GetString(1);
                    FilterBus.Items.Add(new ComboBoxItem { Content = num, Tag = id });
                }
            }

            using (var cmd = new SqliteCommand("SELECT Id, Name FROM Drivers ORDER BY Name", conn))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    var id = r.GetInt32(0);
                    var name = r.IsDBNull(1) ? "" : r.GetString(1);
                    FilterDriver.Items.Add(new ComboBoxItem { Content = name, Tag = id });
                }
            }

            FilterBus.SelectedIndex = 0;
            FilterDriver.SelectedIndex = 0;
        }

        public void LoadRequests()
        {
            _allRequests.Clear();
            using var conn = new SqliteConnection(connectionString);
            conn.Open();

            // УПРОЩЕННЫЙ И ПРАВИЛЬНЫЙ SQL запрос
            string sql = @"
        SELECT 
            R.Id, 
            R.StartPoint, 
            R.EndPoint, 
            R.RouteId,
            R.StartDate, 
            R.StartTime,
            R.EndDate, 
            R.EndTime,
            R.BusId, 
            R.DriverId, 
            R.Status,
            B.Number, 
            B.Model, 
            D.Name as DriverName,
            RT.Name as RouteName, 
            RT.StartPoint as RouteStart, 
            RT.EndPoint as RouteEnd
        FROM RouteRequests R
        LEFT JOIN Buses B ON R.BusId = B.Id
        LEFT JOIN Drivers D ON R.DriverId = D.Id
        LEFT JOIN Routes RT ON R.RouteId = RT.Id
        ORDER BY R.StartDate, R.StartTime
    ";

            using var cmd = new SqliteCommand(sql, conn);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                // ПРАВИЛЬНЫЕ ИНДЕКСЫ КОЛОНОК:
                int id = reader.GetInt32(0);                    // R.Id
                string startPoint = reader.IsDBNull(1) ? "" : reader.GetString(1); // R.StartPoint
                string endPoint = reader.IsDBNull(2) ? "" : reader.GetString(2);   // R.EndPoint
                int? routeId = reader.IsDBNull(3) ? (int?)null : reader.GetInt32(3); // R.RouteId

                string startDate = reader.IsDBNull(4) ? "" : reader.GetString(4);  // R.StartDate
                string startTime = reader.IsDBNull(5) ? "" : reader.GetString(5);  // R.StartTime
                string endDate = reader.IsDBNull(6) ? "" : reader.GetString(6);    // R.EndDate
                string endTime = reader.IsDBNull(7) ? "" : reader.GetString(7);    // R.EndTime

                int? busId = reader.IsDBNull(8) ? (int?)null : reader.GetInt32(8); // R.BusId
                int? driverId = reader.IsDBNull(9) ? (int?)null : reader.GetInt32(9); // R.DriverId
                string status = reader.IsDBNull(10) ? "" : reader.GetString(10);   // R.Status

                string busNumber = reader.IsDBNull(11) ? "" : reader.GetString(11); // B.Number
                string busModel = reader.IsDBNull(12) ? "" : reader.GetString(12);  // B.Model
                string driverName = reader.IsDBNull(13) ? "" : reader.GetString(13); // D.Name as DriverName

                string routeName = reader.IsDBNull(14) ? "" : reader.GetString(14); // RT.Name as RouteName
                string routeStart = reader.IsDBNull(15) ? "" : reader.GetString(15); // RT.StartPoint as RouteStart
                string routeEnd = reader.IsDBNull(16) ? "" : reader.GetString(16);   // RT.EndPoint as RouteEnd

                // ФОРМИРОВАНИЕ ОТОБРАЖЕНИЯ МАРШРУТА
                string routeDisplay;
                if (routeId.HasValue && !string.IsNullOrWhiteSpace(routeName))
                {
                    // Формат: "Маршрут 1 (Центр → Станция)"
                    routeDisplay = $"{routeName} ({routeStart} → {routeEnd})";
                }
                else
                {
                    // Для старых записей без RouteId
                    routeDisplay = $"{startPoint} → {endPoint}";
                }

                // ФОРМИРОВАНИЕ ОТОБРАЖЕНИЯ АВТОБУСА
                string busDisplay = string.IsNullOrWhiteSpace(busNumber) ?
                    "-" :
                    $"{busNumber}" + (string.IsNullOrWhiteSpace(busModel) ? "" : $" / {busModel}");

                var req = new RouteRequest
                {
                    Id = id,
                    StartPoint = startPoint,
                    EndPoint = endPoint,
                    RouteId = routeId,
                    StartDate = startDate,
                    StartTime = startTime,
                    EndDate = endDate,
                    EndTime = endTime,
                    BusId = busId,
                    DriverId = driverId,
                    Status = status,
                    BusDisplay = busDisplay,
                    DriverDisplay = string.IsNullOrWhiteSpace(driverName) ? "-" : driverName,
                    RouteDisplay = routeDisplay
                };

                _allRequests.Add(req);
            }

            ApplyFilters();
        }

        private void ApplyFilters()
        {
            try
            {
                var filtered = _allRequests.AsEnumerable();

                if (FilterStartDate.SelectedDate.HasValue)
                {
                    var start = FilterStartDate.SelectedDate.Value.Date;
                    filtered = filtered.Where(r =>
                    {
                        if (DateTime.TryParse(r.StartDate, out var d)) return d.Date >= start;
                        return false;
                    });
                }

                if (FilterEndDate.SelectedDate.HasValue)
                {
                    var end = FilterEndDate.SelectedDate.Value.Date;
                    filtered = filtered.Where(r =>
                    {
                        if (DateTime.TryParse(r.EndDate, out var d)) return d.Date <= end;
                        return false;
                    });
                }

                if (FilterOnlyFuture.IsChecked == true)
                {
                    var now = DateTime.Now;
                    filtered = filtered.Where(r =>
                    {
                        if (DateTime.TryParse((r.StartDate + " " + r.StartTime).Trim(), out var dt)) return dt >= now;
                        if (DateTime.TryParse(r.StartDate, out var d)) return d >= now.Date;
                        return false;
                    });
                }

                if (FilterBus.SelectedItem is ComboBoxItem bi && bi.Tag is int busId)
                {
                    filtered = filtered.Where(r => r.BusId == busId);
                }

                if (FilterDriver.SelectedItem is ComboBoxItem di && di.Tag is int driverId)
                {
                    filtered = filtered.Where(r => r.DriverId == driverId);
                }

                var txt = FilterText.Text?.Trim();
                if (!string.IsNullOrEmpty(txt))
                {
                    filtered = filtered.Where(r =>
                        (r.RouteDisplay?.IndexOf(txt, StringComparison.OrdinalIgnoreCase) >= 0) ||
                        (r.BusDisplay?.IndexOf(txt, StringComparison.OrdinalIgnoreCase) >= 0) ||
                        (r.DriverDisplay?.IndexOf(txt, StringComparison.OrdinalIgnoreCase) >= 0)
                    );
                }

                var spFilter = FilterStartPoint.Text?.Trim();
                if (!string.IsNullOrEmpty(spFilter))
                {
                    filtered = filtered.Where(r => (r.StartPoint ?? "").IndexOf(spFilter, StringComparison.OrdinalIgnoreCase) >= 0);
                }

                var epFilter = FilterEndPoint.Text?.Trim();
                if (!string.IsNullOrEmpty(epFilter))
                {
                    filtered = filtered.Where(r => (r.EndPoint ?? "").IndexOf(epFilter, StringComparison.OrdinalIgnoreCase) >= 0);
                }

                RequestGrid.ItemsSource = filtered.ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка применения фильтров: {ex.Message}");
            }
        }

        private void AddRequest(object sender, RoutedEventArgs e)
        {
            var w = new AddRequestWindow();
            w.Owner = Application.Current.MainWindow;
            if (w.ShowDialog() == true) LoadData();
        }

        private void EditRequest(object sender, RoutedEventArgs e)
        {
            if (RequestGrid.SelectedItem is RouteRequest sel)
            {
                RouteRequest model = null;

                // ВЫНЕСТИ работу с базой данных в отдельный блок
                using (var conn = new SqliteConnection(connectionString))
                {
                    conn.Open();
                    var cmd = new SqliteCommand("SELECT Id, StartPoint, EndPoint, RouteId, StartDate, StartTime, EndDate, EndTime, BusId, DriverId, Status FROM RouteRequests WHERE Id=@id", conn);
                    cmd.Parameters.AddWithValue("@id", sel.Id);
                    using var r = cmd.ExecuteReader();
                    if (r.Read())
                    {
                        model = new RouteRequest
                        {
                            Id = r.GetInt32(0),
                            StartPoint = r.IsDBNull(1) ? "" : r.GetString(1),
                            EndPoint = r.IsDBNull(2) ? "" : r.GetString(2),
                            RouteId = r.IsDBNull(3) ? (int?)null : r.GetInt32(3),
                            StartDate = r.IsDBNull(4) ? "" : r.GetString(4),
                            StartTime = r.IsDBNull(5) ? "" : r.GetString(5),
                            EndDate = r.IsDBNull(6) ? "" : r.GetString(6),
                            EndTime = r.IsDBNull(7) ? "" : r.GetString(7),
                            BusId = r.IsDBNull(8) ? (int?)null : r.GetInt32(8),
                            DriverId = r.IsDBNull(9) ? (int?)null : r.GetInt32(9),
                            Status = r.IsDBNull(10) ? "" : r.GetString(10)
                        };
                    }
                }

                if (model != null)
                {
                    var w = new AddRequestWindow(model);
                    w.Owner = Application.Current.MainWindow;
                    if (w.ShowDialog() == true)
                    {
                        // ЗАКРЫТЬ окно перед обновлением данных
                        LoadData();
                    }
                }
                else
                {
                    MessageBox.Show("Не удалось загрузить выбранную запись.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else
            {
                MessageBox.Show("Выберите запись для редактирования.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void DeleteRequest(object sender, RoutedEventArgs e)
        {
            if (RequestGrid.SelectedItem is RouteRequest sel)
            {
                if (MessageBox.Show("Удалить выбранный рейс?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    try
                    {
                        using var conn = new SqliteConnection(connectionString);
                        conn.Open();
                        var cmd = new SqliteCommand("DELETE FROM RouteRequests WHERE Id=@id", conn);
                        cmd.Parameters.AddWithValue("@id", sel.Id);
                        cmd.ExecuteNonQuery();
                        LoadData();
                    }
                    catch (SqliteException ex) when (ex.SqliteErrorCode == 5)
                    {
                        MessageBox.Show("База данных временно заблокирована. Попробуйте еще раз.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else MessageBox.Show("Выберите запись для удаления.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void FindRequest(object sender, RoutedEventArgs e)
        {
            var w = new SearchRouteWindow();
            w.Owner = Application.Current.MainWindow;
            w.ShowDialog();
        }
    }
}